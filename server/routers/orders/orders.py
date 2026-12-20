from datetime import datetime
from fastapi import APIRouter, HTTPException, Header
from auth_helper import get_token_user, require_roles
from data_base.CRUD_commands import CatalogCommands, OrderCommands, UserCommands
from data_base.models import Order, Review
from db import get_session
from logger import log_info, log_warning
from routers.orders.schemas import OrderCreate, OrderItemAdd, OrderStatusUpdate
from routers.orders.common import (
    SERVICE_TYPES,
    PART_TYPES,
    order_summary,
    order_details,
    history_list,
    next_order_number,
)

router = APIRouter(tags=["Orders"])

ORDER_SORTS = ["date_desc", "date_asc", "cost_desc", "cost_asc"]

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
        result = []
        query = search.strip().lower() if search else None

        for order in orders:
            if status_id is not None and order.status_id != status_id:
                continue
            if master_id is not None and order.master_id != master_id:
                continue
            if user_id is not None and order.user_id != user_id:
                continue
            if query:
                haystack = " ".join([
                    order.order_number or "",
                    order.client.full_name if order.client else "",
                    order.client.login if order.client else "",
                    order.device.model if order.device else "",
                    order.device.serial_number if order.device else "",
                    order.malfunction or "",
                ]).lower()
                if query not in haystack:
                    continue
            result.append(order)

        if sort_by == "date_asc":
            result.sort(key=lambda o: o.created_at or datetime.min)
        elif sort_by == "date_desc":
            result.sort(key=lambda o: o.created_at or datetime.min, reverse=True)
        elif sort_by == "cost_desc":
            result.sort(key=lambda o: order_summary(o)["total_cost"], reverse=True)
        elif sort_by == "cost_asc":
            result.sort(key=lambda o: order_summary(o)["total_cost"])

        return [order_summary(order) for order in result]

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
def get_my_orders(authorization: str | None = Header(default=None)):
    with get_session() as s:
        user = get_token_user(s, authorization)
        orders = OrderCommands(s).get_orders_by_user(user.id)
        return [order_summary(order) for order in orders]

@router.get("/orders/{order_id}")
def get_order(order_id: int, authorization: str | None = Header(default=None)):
    with get_session() as s:
        user = get_token_user(s, authorization)
        oc = OrderCommands(s)
        order = oc.get_order(order_id)
        if order is None:
            raise HTTPException(status_code=404, detail="Заявка не найдена")
        if user.role == "client" and order.user_id != user.id:
            raise HTTPException(status_code=403, detail="Отказано в доступе")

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
            raise HTTPException(status_code=403, detail="Устройство принадлежит другому пользователю")

        statuses = oc.get_statuses()
        if len(statuses) == 0:
            first_status = oc.create_status("Новая заявка", 1)
        else:
            first_status = statuses[0]

        number = next_order_number(s)
        order = oc.create_order(number, device.user_id, device.id, first_status.id, malfunction)
        oc.add_status_history(order.id, first_status.id)
        s.commit()
        log_info("Orders", f"Создана заявка {order.order_number} пользователем {user.login}")
        return order_details(order)

@router.patch("/orders/{order_id}/status")
def update_order_status(order_id: int, data: OrderStatusUpdate, authorization: str | None = Header(default=None)):
    with get_session() as s:
        staff = require_roles(s, authorization, ("master", "admin"))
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
        log_info("Orders", f"{staff.login} изменил статус заявки {order.order_number} на {status.name}")
        return order_details(order)

def _add_order_item(order_id, data, kind, authorization):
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
                raise HTTPException(status_code=400, detail="Недостаточно запчастей на складе")
            cc.update_catalog_item(item, stock_qty=stock - data.quantity)

        oc.create_order_item(order.id, item.id, data.quantity, item.price)
        s.commit()
        log_info("Orders", f"{staff.login} добавил {kind} {item.name} в заявку {order.order_number}")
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
        order = oc.get_order(order_id)
        if order is None:
            raise HTTPException(status_code=404, detail="Заявка не найдена")
        order_item = oc.get_order_item(order_item_id)
        if order_item is None or order_item.order_id != order_id:
            raise HTTPException(status_code=404, detail="Позиция заявки не найдена")

        cc = CatalogCommands(s)
        cat_item = cc.get_catalog_item(order_item.catalog_item_id)
        if cat_item is not None and (cat_item.item_type or "").lower() in PART_TYPES:
            cc.update_catalog_item(cat_item, stock_qty=(cat_item.stock_qty or 0) + order_item.quantity)

        oc.delete_order_item(order_item)
        s.commit()
        log_info("Orders", f"{staff.login} удалил позицию {order_item_id} из заявки {order.order_number}")
        return order_details(order)

@router.delete("/orders/{order_id}")
def delete_order(order_id: int, authorization: str | None = Header(default=None)):
    with get_session() as s:
        staff = require_roles(s, authorization, ("admin",))
        oc = OrderCommands(s)
        order = oc.get_order(order_id)
        if order is None:
            raise HTTPException(status_code=404, detail="Заявка не найдена")

        s.query(Review).filter(Review.order_id == order.id).update({Review.order_id: None})
        cc = CatalogCommands(s)
        for order_item in list(order.items):
            cat_item = cc.get_catalog_item(order_item.catalog_item_id)
            if cat_item is not None and (cat_item.item_type or "").lower() in PART_TYPES:
                cc.update_catalog_item(cat_item, stock_qty=(cat_item.stock_qty or 0) + order_item.quantity)
            oc.delete_order_item(order_item)
        for history in list(order.status_history):
            s.delete(history)
        oc.delete_order(order)
        s.commit()
        log_info("Orders", f"Администратор {staff.login} удалил заявку {order.order_number}")
        return {"message": f"Заявка {order_id} удалена"}
