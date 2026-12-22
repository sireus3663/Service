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
    device_type = data.device_type.strip()
    model = data.model.strip()
    serial_number = data.serial_number.strip()
    if not device_type or not model or not serial_number:
        raise HTTPException(status_code=400, detail="Поля устройства не могут быть пустыми")
    with get_session() as s:
        uc = UserCommands(s)
        user = get_token_user(s, authorization)
        d = uc.create_device(user.id, device_type, model, serial_number)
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
        for key, val in list(fields.items()):
            if val is None or not val.strip():
                raise HTTPException(status_code=400, detail="Поля устройства не могут быть пустыми")
            fields[key] = val.strip()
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
        if len(d.orders) > 0:
            raise HTTPException(status_code=400, detail="Нельзя удалить устройство, оно используется в заявках")
        uc.delete_device(d)
        s.commit()
        return {"detail": "Устройство удалено"}
