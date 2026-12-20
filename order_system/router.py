from datetime import datetime
from fastapi import APIRouter, Header, HTTPException
from auth_helper import get_token_user, require_roles
from data_base.CRUD_commands import CatalogCommands, OrderCommands, UserCommands
from data_base.models import Order, OrderStatusHistory
from db import get_session
from logger import log_info, log_warning
from order_system.schemas import (
    OrderCreate,
    OrderItemAdd,
    OrderStatusUpdate,
    StatusCreate,
    StatusUpdate,
)
router = APIRouter(tags=["Orders"])

SERVICE_TYPES = ["service", "услуга"]
PART_TYPES = ["part", "запчасть", "запчасти"]
ORDER_SORTS = ["date_desc", "date_asc", "cost_desc", "cost_asc"]

def order_total(order):
    total = 0
    for item in order.items:
        total += float(item.price_at_order) * item.quantity
    return round(total, 2)

def order_summary(order):
    client_name = order.client.full_name if order.client is not None else ""
    device_type = order.device.device_type if order.device is not None else ""
    device_model = order.device.model if order.device is not None else ""
    serial_number = order.device.serial_number if order.device is not None else ""
    master_name = order.master.full_name if order.master is not None else ""
    status_name = order.status.name if order.status is not None else ""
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
        name = item.catalog_item.name if item.catalog_item is not None else ""
        item_type = item.catalog_item.item_type if item.catalog_item is not None else ""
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
    return [
        {
            "status_id": row.status_id,
            "status_name": row.status.name if row.status is not None else "",
            "changed_at": row.changed_at,
        }
        for row in history
    ]

def next_order_number(session):
    prefix = f"REQ-{datetime.now().year}-"
    max_suffix = 0
    for order in session.query(Order).all():
        number = order.order_number
        if number is None or not number.startswith(prefix):
            continue
        suffix = number[len(prefix):]
        if suffix.isdigit():
            max_suffix = max(max_suffix, int(suffix))
    return f"{prefix}{max_suffix + 1:03d}"

@router.get("/orders")
def get_orders(
    search: str | None = None,
    status_id: int | None = None,
    master_id: int | None = None,
    user_id: int | None = None,
    sort_by: str | None = None,
    authorization: str | None = Header(default=None),
):
    if sort_by is not None and sort_by not in ORDER_SORTS:
        raise HTTPException(status_code=400, detail=f"Некорректная сортировка. Доступно: {', '.join(ORDER_SORTS)}")
    with get_session() as s:
        require_roles(s, authorization, ("master", "admin"))
        orders = OrderCommands(s).get_orders()
        query = search.strip().lower() if search else None
        result = []
        for order in orders:
            if status_id is not None and order.status_id != status_id:
                continue
            if master_id is not None and order.master_id != master_id:
                continue
            if user_id is not None and order.user_id != user_id:
                continue
            summary = order_summary(order)
            if query:
                haystack = f"{summary['order_number']} {summary['client_name']} {summary['malfunction']} {summary['device_model']}".lower()
                if query not in haystack:
                    continue
            result.append(summary)

        if sort_by == "date_desc":
            result.sort(key=lambda o: o["created_at"] or datetime.min, reverse=True)
        elif sort_by == "date_asc":
            result.sort(key=lambda o: o["created_at"] or datetime.min)
        elif sort_by == "cost_desc":
            result.sort(key=lambda o: o["total_cost"], reverse=True)
        elif sort_by == "cost_asc":
            result.sort(key=lambda o: o["total_cost"])
        return result

@router.get("/orders/statuses")
def get_order_statuses():
    with get_session() as s:
        statuses = OrderCommands(s).get_statuses()
        return [{"id": st.id, "name": st.name, "sort_order": st.sort_order} for st in statuses]

@router.post("/orders/statuses", status_code=201)
def create_order_status(data: StatusCreate, authorization: str | None = Header(default=None)):
    name = data.name.strip()
    if not name:
        raise HTTPException(status_code=400, detail="Название статуса не может быть пустым")
    with get_session() as s:
        require_roles(s, authorization, ("admin",))
        oc = OrderCommands(s)
        if oc.get_status_by_name(name) is not None:
            raise HTTPException(status_code=409, detail="Такой статус уже существует")
        st = oc.create_status(name, data.sort_order)
        s.commit()
        return {"id": st.id, "name": st.name, "sort_order": st.sort_order}

@router.put("/orders/statuses/{status_id}")
def update_order_status_item(
    status_id: int,
    data: StatusUpdate,
    authorization: str | None = Header(default=None),
):
    with get_session() as s:
        require_roles(s, authorization, ("admin",))
        oc = OrderCommands(s)
        st = oc.get_status(status_id)
        if st is None:
            raise HTTPException(status_code=404, detail="Статус не найден")
        fields = data.model_dump(exclude_none=True)
        if "name" in fields:
            fields["name"] = fields["name"].strip()
            if not fields["name"]:
                raise HTTPException(status_code=400, detail="Название статуса не может быть пустым")
            other = oc.get_status_by_name(fields["name"])
            if other is not None and other.id != st.id:
                raise HTTPException(status_code=409, detail="Такой статус уже существует")
        if fields:
            oc.update_status(st, **fields)
            s.commit()
        return {"id": st.id, "name": st.name, "sort_order": st.sort_order}

@router.delete("/orders/statuses/{status_id}")
def delete_order_status_item(status_id: int, authorization: str | None = Header(default=None)):
    with get_session() as s:
        require_roles(s, authorization, ("admin",))
        oc = OrderCommands(s)
        st = oc.get_status(status_id)
        if st is None:
            raise HTTPException(status_code=404, detail="Статус не найден")
        used_in_orders = len(oc.get_orders_by_status(status_id)) > 0
        used_in_history = s.query(OrderStatusHistory).filter(OrderStatusHistory.status_id == status_id).first() is not None
        if used_in_orders or used_in_history:
            raise HTTPException(status_code=400, detail="Нельзя удалить статус, он используется в заявках")
        oc.delete_status(st)
        s.commit()
        return {"message": f"Статус {status_id} удален"}

@router.get("/orders/track/{order_number}")
def track_order(order_number: str):
    with get_session() as s:
        order = s.query(Order).filter(Order.order_number == order_number).first()
        if order is None:
            raise HTTPException(status_code=404, detail="Заявка не найдена")
        history = OrderCommands(s).get_status_history(order.id)
        return {
            "order_number": order.order_number,
            "status_name": order.status.name if order.status is not None else "",
            "total_cost": order_total(order),
            "created_at": order.created_at,
            "history": history_list(history),
        }

@router.get("/me/orders")
def get_my_orders(authorization: str | None = Header(default=None)):
    with get_session() as s:
        user = get_token_user(s, authorization)
        orders = OrderCommands(s).get_orders_by_user(user.id)
        return [order_summary(o) for o in orders]

@router.get("/orders/{order_id}")
def get_order(order_id: int, authorization: str | None = Header(default=None)):
    with get_session() as s:
        user = get_token_user(s, authorization)
        oc = OrderCommands(s)
        order = oc.get_order(order_id)
        if order is None:
            raise HTTPException(status_code=404, detail="Заявка не найдена")
        if user.role == "client" and order.user_id != user.id:
            raise HTTPException(status_code=403, detail="Нет доступа к чужой заявке")
        history = oc.get_status_history(order.id)
        data = order_details(order)
        data["history"] = history_list(history)
        return data

@router.post("/orders", status_code=201)
def create_order(data: OrderCreate, authorization: str | None = Header(default=None)):
    malfunction = data.malfunction.strip()
    if not malfunction:
        raise HTTPException(status_code=400, detail="Описание неисправности не может быть пустым")
    with get_session() as s:
        user = get_token_user(s, authorization)
        uc = UserCommands(s)
        oc = OrderCommands(s)
        device = uc.get_device(data.device_id)
        if device is None:
            raise HTTPException(status_code=404, detail="Устройство не найдено")
        if device.user_id != user.id and user.role != "admin":
            raise HTTPException(status_code=403, detail="Устройство не принадлежит пользователю")
        statuses = oc.get_statuses()
        first_status = statuses[0] if statuses else oc.create_status("Новая заявка", 1)
        number = next_order_number(s)
        order = oc.create_order(number, device.user_id, device.id, first_status.id, malfunction)
        oc.add_status_history(order.id, first_status.id)
        s.commit()
        log_info("Orders", f"{user.login} создал заявку {order.order_number}")
        return order_details(order)

@router.patch("/orders/{order_id}/status")
def update_order_status(
    order_id: int,
    data: OrderStatusUpdate,
    authorization: str | None = Header(default=None),
):
    with get_session() as s:
        staff = require_roles(s, authorization, ("master", "admin"))
        oc = OrderCommands(s)
        order = oc.get_order(order_id)
        if order is None:
            raise HTTPException(status_code=404, detail="Заявка не найдена")
        if oc.get_status(data.status_id) is None:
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
        log_info("Orders", f"{staff.login} изменил статус {order.order_number} -> status_id={data.status_id}")
        return order_details(order)

def _add_order_item(order_id: int, data: OrderItemAdd, kind: str, authorization: str | None):
    with get_session() as s:
        staff = require_roles(s, authorization, ("master", "admin"))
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
                log_warning("Orders", f"Нехватка на складе: item_id={item.id}, stock={stock}, qty={data.quantity}")
                raise HTTPException(status_code=409, detail="Недостаточно запчастей на складе")
            cc.update_catalog_item(item, stock_qty=stock - data.quantity)
        oc.create_order_item(order.id, item.id, data.quantity, item.price)
        s.commit()
        log_info("Orders", f"{staff.login} добавил {kind} id={item.id} x{data.quantity} в {order.order_number}")
        return order_details(order)

@router.post("/orders/{order_id}/services", status_code=201)
def add_order_service(order_id: int, data: OrderItemAdd, authorization: str | None = Header(default=None)):
    return _add_order_item(order_id, data, "service", authorization)

@router.post("/orders/{order_id}/parts", status_code=201)
def add_order_part(order_id: int, data: OrderItemAdd, authorization: str | None = Header(default=None)):
    return _add_order_item(order_id, data, "part", authorization)

@router.delete("/orders/{order_id}/items/{order_item_id}")
def delete_order_item(order_id: int, order_item_id: int, authorization: str | None = Header(default=None)):
    with get_session() as s:
        staff = require_roles(s, authorization, ("master", "admin"))
        oc = OrderCommands(s)
        cc = CatalogCommands(s)
        order = oc.get_order(order_id)
        if order is None:
            raise HTTPException(status_code=404, detail="Заявка не найдена")
        order_item = oc.get_order_item(order_item_id)
        if order_item is None or order_item.order_id != order_id:
            raise HTTPException(status_code=404, detail="Позиция в заявке не найдена")
        cat_item = cc.get_catalog_item(order_item.catalog_item_id)
        if cat_item is not None and (cat_item.item_type or "").lower() in PART_TYPES:
            cc.update_catalog_item(cat_item, stock_qty=(cat_item.stock_qty or 0) + order_item.quantity)
        oc.delete_order_item(order_item)
        s.commit()
        log_info("Orders", f"{staff.login} удалил позицию id={order_item_id} из {order.order_number}")
        return order_details(order)

@router.delete("/orders/{order_id}")
def delete_order(order_id: int, authorization: str | None = Header(default=None)):
    with get_session() as s:
        admin = require_roles(s, authorization, ("admin",))
        oc = OrderCommands(s)
        order = oc.get_order(order_id)
        if order is None:
            raise HTTPException(status_code=404, detail="Заявка не найдена")
        for rev in list(order.reviews):
            rev.order_id = None
        for it in list(order.items):
            oc.delete_order_item(it)
        for hist in list(order.status_history):
            s.delete(hist)
        oc.delete_order(order)
        s.commit()
        log_info("Orders", f"{admin.login} удалил заявку id={order_id}")
        return {"message": f"Заявка {order_id} удалена"}