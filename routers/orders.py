from fastapi import APIRouter, HTTPException
from data_base.CRUD_commands import OrderCommands
from data_base.models import Order
from db import get_session
from schemas import OrderCreate, OrderStatusUpdate
router = APIRouter(prefix="/orders", tags=["Orders"])

def _order_dict(order):
    return {
        "id": order.id,
        "order_number": order.order_number,
        "user_id": order.user_id,
        "device_id": order.device_id,
        "master_id": order.master_id,
        "status_id": order.status_id,
        "status_name": order.status.name if order.status else "",
        "malfunction": order.malfunction,
        "created_at": order.created_at,
    }

@router.get("")
def get_orders():
    with get_session() as s:
        orders = OrderCommands(s).get_orders()
        return [_order_dict(o) for o in orders]

@router.get("/track/{order_number}")
def track_order(order_number: str):
    with get_session() as s:
        order = s.query(Order).filter(Order.order_number == order_number).first()
        if not order:
            raise HTTPException(status_code=404, detail="Заявка не найдена")
        history = OrderCommands(s).get_status_history(order.id)
        return {
            "order_number": order.order_number,
            "status_name": order.status.name if order.status else "",
            "created_at": order.created_at,
            "history": [{"status_id": h.status_id, "changed_at": h.changed_at} for h in history],
        }

@router.post("", status_code=201)
def create_order(data: OrderCreate):
    with get_session() as s:
        oc = OrderCommands(s)
        statuses = oc.get_statuses()
        first_status = statuses[0] if statuses else oc.create_status("Новая заявка", 1)
        number = f"REQ-2026-{s.query(Order).count() + 1:03d}"
        order = oc.create_order(number, data.user_id, data.device_id, first_status.id, data.malfunction)
        oc.add_status_history(order.id, first_status.id)
        s.commit()
        return _order_dict(order)

@router.patch("/{order_id}/status")
def update_status(order_id: int, data: OrderStatusUpdate):
    with get_session() as s:
        oc = OrderCommands(s)
        order = oc.get_order(order_id)
        if not order:
            raise HTTPException(status_code=404, detail="Заявка не найдена")
        fields = {"status_id": data.status_id}
        if data.master_id is not None:
            fields["master_id"] = data.master_id
        oc.update_order(order, **fields)
        oc.add_status_history(order.id, data.status_id)
        s.commit()
        return _order_dict(order)