from fastapi import APIRouter, HTTPException, Header
from auth_helper import get_token_user
from data_base.CRUD_commands import UserCommands
from db import get_session
from routers.accounts.schemas import DeviceCreateRequest, DeviceUpdateRequest

router = APIRouter(prefix="/device", tags=["Device"])


@router.get("")
def get_my_devices(authorization: str | None = Header(default=None)):
    with get_session() as s:
        uc = UserCommands(s)
        user = get_token_user(s, authorization)
        devices = uc.get_devices_by_user(user.id)
        clearDevices = []
        for d in devices:
            device = {
                "id": d.id,
                "device_type": d.device_type,
                "model": d.model,
                "serial_number": d.serial_number,
                "created_at": d.created_at,
            }
            clearDevices.append(device)
        return clearDevices


@router.post("", status_code=201)
def create_device(data: DeviceCreateRequest, authorization: str | None = Header(default=None)):
    with get_session() as s:
        uc = UserCommands(s)
        user = get_token_user(s, authorization)
        d = uc.create_device(user.id, data.device_type, data.model, data.serial_number)
        s.commit()
        return {"id": d.id, "device_type": d.device_type, "model": d.model, "serial_number": d.serial_number, "created_at": d.created_at}


@router.patch("/{device_id}")
def update_device(device_id: int, data: DeviceUpdateRequest, authorization: str | None = Header(default=None)):
    with get_session() as s:
        uc = UserCommands(s)
        user = get_token_user(s, authorization)
        d = uc.get_device(device_id)
        if not d:
            raise HTTPException(status_code=404, detail="Устройство не найдено")
        if d.user_id != user.id:
            raise HTTPException(status_code=403, detail="Чужое устройство")
        fields = data.model_dump(exclude_unset=True)
        if not fields:
            raise HTTPException(status_code=400, detail="Нет полей для изменения")
        uc.update_device(d, **fields)
        s.commit()
        return {"id": d.id, "device_type": d.device_type, "model": d.model, "serial_number": d.serial_number, "created_at": d.created_at}


@router.delete("/{device_id}")
def delete_device(device_id: int, authorization: str | None = Header(default=None)):
    with get_session() as s:
        uc = UserCommands(s)
        user = get_token_user(s, authorization)
        d = uc.get_device(device_id)
        if not d:
            raise HTTPException(status_code=404, detail="Устройство не найдено")
        if d.user_id != user.id:
            raise HTTPException(status_code=403, detail="Отказанно в доступе")
        uc.delete_device(d)
        s.commit()
        return {"detail": "Устройство удалено"}
