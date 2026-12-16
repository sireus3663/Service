import bcrypt
from fastapi import APIRouter, HTTPException
from data_base.CRUD_commands import UserCommands
from db import get_session
from schemas import DeviceCreate, LoginRequest, RegisterRequest
router = APIRouter(prefix="/auth", tags=["Auth"])

@router.post("/register", status_code=201)
def register(data: RegisterRequest):
    with get_session() as s:
        uc = UserCommands(s)
        if uc.get_user_by_login(data.login):
            raise HTTPException(status_code=409, detail="Логин уже занят")
        pwd_hash = bcrypt.hashpw(data.password.encode(), bcrypt.gensalt()).decode()
        user = uc.create_user(data.login, data.email, pwd_hash, data.full_name, data.phone)
        s.commit()
        return {"id": user.id, "login": user.login, "email": user.email, "full_name": user.full_name, "role": user.role}

@router.post("/login")
def login(data: LoginRequest):
    with get_session() as s:
        user = UserCommands(s).get_user_by_login(data.login)
        if not user or not bcrypt.checkpw(data.password.encode(), user.password_hash.encode()):
            raise HTTPException(status_code=401, detail="Неверный логин или пароль")
        return {"id": user.id, "login": user.login, "full_name": user.full_name, "role": user.role}

@router.get("/devices/{user_id}")
def get_devices(user_id: int):
    with get_session() as s:
        devices = UserCommands(s).get_devices_by_user(user_id)
        return [{"id": d.id, "device_type": d.device_type, "model": d.model, "serial_number": d.serial_number} for d in devices]

@router.post("/devices", status_code=201)
def add_device(data: DeviceCreate):
    with get_session() as s:
        d = UserCommands(s).create_device(data.user_id, data.device_type, data.model, data.serial_number)
        s.commit()
        return {"id": d.id, "user_id": d.user_id, "device_type": d.device_type, "model": d.model, "serial_number": d.serial_number}