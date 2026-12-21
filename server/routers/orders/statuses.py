from fastapi import APIRouter, HTTPException, Header
from auth_helper import require_roles
from data_base.CRUD_commands import OrderCommands
from data_base.models import OrderStatusHistory
from db import get_session
from logger import log_info
from routers.orders.schemas import StatusCreate, StatusUpdate

router = APIRouter(tags=["Orders"])

@router.get("/orders/statuses")
def get_order_statuses():
    with get_session() as s:
        statuses = OrderCommands(s).get_statuses()
        return [
            {"id": status.id, "name": status.name, "sort_order": status.sort_order}
            for status in statuses
        ]

@router.post("/orders/statuses", status_code=201)
def create_order_status(data: StatusCreate, authorization: str | None = Header(default=None)):
    name = data.name.strip()
    if not name:
        raise HTTPException(status_code=400, detail="Название статуса не может быть пустым")
    with get_session() as s:
        admin = require_roles(s, authorization, ("admin",))
        oc = OrderCommands(s)
        if oc.get_status_by_name(name) is not None:
            raise HTTPException(status_code=409, detail="Статус с таким названием уже существует")
        status = oc.create_status(name, data.sort_order)
        s.commit()
        log_info("Orders", f"Администратор {admin.login} создал статус {status.name}")
        return {"id": status.id, "name": status.name, "sort_order": status.sort_order}

@router.put("/orders/statuses/{status_id}")
def update_order_status_item(status_id: int, data: StatusUpdate, authorization: str | None = Header(default=None)):
    with get_session() as s:
        admin = require_roles(s, authorization, ("admin",))
        oc = OrderCommands(s)
        status = oc.get_status(status_id)
        if status is None:
            raise HTTPException(status_code=404, detail="Статус не найден")
        fields = data.model_dump(exclude_none=True)
        if "name" in fields:
            fields["name"] = fields["name"].strip()
            if not fields["name"]:
                raise HTTPException(status_code=400, detail="Название статуса не может быть пустым")
            existing = oc.get_status_by_name(fields["name"])
            if existing is not None and existing.id != status.id:
                raise HTTPException(status_code=409, detail="Статус с таким названием уже существует")
        if fields:
            oc.update_status(status, **fields)
            s.commit()
            log_info("Orders", f"Администратор {admin.login} изменил статус {status.id}")
        return {"id": status.id, "name": status.name, "sort_order": status.sort_order}

@router.delete("/orders/statuses/{status_id}")
def delete_order_status_item(status_id: int, authorization: str | None = Header(default=None)):
    with get_session() as s:
        admin = require_roles(s, authorization, ("admin",))
        oc = OrderCommands(s)
        status = oc.get_status(status_id)
        if status is None:
            raise HTTPException(status_code=404, detail="Статус не найден")
        if len(oc.get_orders_by_status(status_id)) > 0:
            raise HTTPException(status_code=400, detail="Нельзя удалить статус, он используется в заявках")
        history = s.query(OrderStatusHistory).filter(OrderStatusHistory.status_id == status_id).all()
        if history:
            raise HTTPException(status_code=400, detail="Нельзя удалить статус, он используется в истории заявок")
        oc.delete_status(status)
        s.commit()
        log_info("Orders", f"Администратор {admin.login} удалил статус {status_id}")
        return {"message": f"Статус {status_id} удален"}
