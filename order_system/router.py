from datetime import datetime

from fastapi import APIRouter, HTTPException
from data_base.CRUD_commands import CatalogCommands, OrderCommands, UserCommands
from data_base.models import Order
from db import get_session
from order_system.schemas import OrderCreate, OrderItemAdd, OrderStatusUpdate

router = APIRouter(tags=["Orders"])

SERVICE_TYPES = ["service", "услуга"]
PART_TYPES = ["part", "запчасть", "запчасти"]


def order_total(order):
    total = 0
    for item in order.items:
        total += float(item.price_at_order) * item.quantity
    return round(total, 2)


def order_summary(order):
    client_name = ""
    if order.client is not None:
        client_name = order.client.full_name

    device_type = ""
    device_model = ""
    serial_number = ""
    if order.device is not None:
        device_type = order.device.device_type
        device_model = order.device.model
        serial_number = order.device.serial_number

    master_name = ""
    if order.master is not None:
        master_name = order.master.full_name

    status_name = ""
    if order.status is not None:
        status_name = order.status.name

    return {
        "id": order.id,
        "order_number": order.order_number,
        "user_id": order.user_id,
        "client_name": client_name,
        "device_id": order.device_id,
        "device_type": device_type,
        "device_model": device_model,
        "serial_number": serial_number,
        "master_id": order.master_id,
        "master_name": master_name,
        "status_id": order.status_id,
        "status_name": status_name,
        "malfunction": order.malfunction,
        "created_at": order.created_at,
        "total_cost": order_total(order),
    }


def order_details(order):
    data = order_summary(order)
    items = []
    for item in order.items:
        name = ""
        item_type = ""
        if item.catalog_item is not None:
            name = item.catalog_item.name
            item_type = item.catalog_item.item_type

        items.append({
            "id": item.id,
            "catalog_item_id": item.catalog_item_id,
            "name": name,
            "item_type": item_type,
            "quantity": item.quantity,
            "price_at_order": float(item.price_at_order),
            "sum": round(float(item.price_at_order) * item.quantity, 2),
        })

    data["items"] = items
    return data


def history_list(history):
    result = []
    for row in history:
        status_name = ""
        if row.status is not None:
            status_name = row.status.name

        result.append({
            "status_id": row.status_id,
            "status_name": status_name,
            "changed_at": row.changed_at,
        })
    return result


def next_order_number(session):
    prefix = f"REQ-{datetime.now().year}-"
    max_suffix = 0
    orders = session.query(Order).all()

    for order in orders:
        number = order.order_number
        if number is None or not number.startswith(prefix):
            continue
        suffix = number[len(prefix):]
        if suffix.isdigit():
            value = int(suffix)
            if value > max_suffix:
                max_suffix = value

    return f"{prefix}{max_suffix + 1:03d}"


@router.get("/orders")
def get_orders(status_id: int | None = None, master_id: int | None = None, user_id: int | None = None):
    with get_session() as s:
        orders = OrderCommands(s).get_orders()
        result = []

        for order in orders:
            if status_id is not None and order.status_id != status_id:
                continue
            if master_id is not None and order.master_id != master_id:
                continue
            if user_id is not None and order.user_id != user_id:
                continue
            result.append(order_summary(order))

        return result


@router.get("/orders/statuses")
def get_order_statuses():
    with get_session() as s:
        statuses = OrderCommands(s).get_statuses()
        result = []

        for status in statuses:
            result.append({
                "id": status.id,
                "name": status.name,
                "sort_order": status.sort_order
            })

        return result


@router.get("/orders/track/{order_number}")
def track_order(order_number: str):
    with get_session() as s:
        order = s.query(Order).filter(Order.order_number == order_number).first()
        if order is None:
            raise HTTPException(status_code=404, detail="Заявка не найдена")

        history = OrderCommands(s).get_status_history(order.id)
        data = order_details(order)
        data["history"] = history_list(history)
        return data


@router.get("/me/orders")
def get_my_orders(user_id: int):
    with get_session() as s:
        user = UserCommands(s).get_user(user_id)
        if user is None:
            raise HTTPException(status_code=404, detail="Пользователь не найден")

        orders = OrderCommands(s).get_orders_by_user(user_id)
        result = []

        for order in orders:
            result.append(order_summary(order))

        return result


@router.get("/orders/{order_id}")
def get_order(order_id: int):
    with get_session() as s:
        oc = OrderCommands(s)
        order = oc.get_order(order_id)
        if order is None:
            raise HTTPException(status_code=404, detail="Заявка не найдена")

        history = oc.get_status_history(order.id)
        data = order_details(order)
        data["history"] = history_list(history)
        return data


@router.post("/orders", status_code=201)
def create_order(data: OrderCreate):
    with get_session() as s:
        uc = UserCommands(s)
        oc = OrderCommands(s)

        user = uc.get_user(data.user_id)
        if user is None:
            raise HTTPException(status_code=404, detail="Пользователь не найден")

        device = uc.get_device(data.device_id)
        if device is None:
            raise HTTPException(status_code=404, detail="Устройство не найдено")

        if device.user_id != data.user_id:
            raise HTTPException(status_code=400, detail="Устройство не принадлежит пользователю")

        statuses = oc.get_statuses()
        if len(statuses) == 0:
            first_status = oc.create_status("Новая заявка", 1)
        else:
            first_status = statuses[0]

        number = next_order_number(s)
        order = oc.create_order(number, data.user_id, data.device_id, first_status.id, data.malfunction)
        oc.add_status_history(order.id, first_status.id)
        s.commit()
        return order_details(order)


@router.patch("/orders/{order_id}/status")
def update_order_status(order_id: int, data: OrderStatusUpdate):
    with get_session() as s:
        oc = OrderCommands(s)
        order = oc.get_order(order_id)
        if order is None:
            raise HTTPException(status_code=404, detail="Заявка не найдена")

        status = oc.get_status(data.status_id)
        if status is None:
            raise HTTPException(status_code=404, detail="Статус не найден")

        fields = {"status_id": data.status_id}
        if data.master_id is not None:
            master = UserCommands(s).get_user(data.master_id)
            if master is None:
                raise HTTPException(status_code=404, detail="Мастер не найден")
            if master.role != "master":
                raise HTTPException(status_code=400, detail="Пользователь не является мастером")
            fields["master_id"] = data.master_id

        status_changed = order.status_id != data.status_id
        oc.update_order(order, **fields)
        if status_changed:
            oc.add_status_history(order.id, data.status_id)
        s.commit()
        return order_details(order)


def _add_order_item(order_id, data, kind):
    with get_session() as s:
        oc = OrderCommands(s)
        order = oc.get_order(order_id)
        if order is None:
            raise HTTPException(status_code=404, detail="Заявка не найдена")

        cc = CatalogCommands(s)
        item = cc.get_catalog_item(data.catalog_item_id)
        if item is None:
            raise HTTPException(status_code=404, detail="Позиция каталога не найдена")

        item_type = (item.item_type or "").lower()
        if kind == "service" and item_type not in SERVICE_TYPES:
            raise HTTPException(status_code=400, detail="Позиция не является услугой")
        if kind == "part" and item_type not in PART_TYPES:
            raise HTTPException(status_code=400, detail="Позиция не является запчастью")

        if kind == "part":
            stock = item.stock_qty or 0
            if stock < data.quantity:
                raise HTTPException(status_code=400, detail="Недостаточно запчастей на складе")
            cc.update_catalog_item(item, stock_qty=stock - data.quantity)

        oc.create_order_item(order.id, item.id, data.quantity, item.price)
        s.commit()
        return order_details(order)


@router.post("/orders/{order_id}/services", status_code=201)
def add_order_service(order_id: int, data: OrderItemAdd):
    return _add_order_item(order_id, data, "service")


@router.post("/orders/{order_id}/parts", status_code=201)
def add_order_part(order_id: int, data: OrderItemAdd):
    return _add_order_item(order_id, data, "part")
