import bcrypt
from fastapi import APIRouter, HTTPException, Header
from data_base.CRUD_commands import UserCommands
from db import get_session
from schemas import LoginRequest, RegisterRequest, ActionRequest, ChagePasswordRequest
from routers.acc_sys.tokenizer import Tokenizer
router = APIRouter(prefix="/auth", tags=["Auth"])

@router.post("/register", status_code=201) #создание акка и возвращение токена
def register(data: RegisterRequest):
    with get_session() as s:
        uc = UserCommands(s)
        t = Tokenizer(s, uc)
        if uc.get_user_by_login(data.login):
            raise HTTPException(status_code=409, detail="Логин уже занят")
        if uc.get_user_by_email(data.email):
            raise HTTPException(status_code=409, detail="Пользователь с таким емаил уже существует")
        password_hash = bcrypt.hashpw(data.password.encode(), bcrypt.gensalt()).decode()
        user = uc.create_user(data.login, data.email, password_hash, data.full_name, data.phone)
        token = t.create_token(user.id)
        s.commit()
        return {"user_id":user.id, "login": user.login, "email": user.email, "full_name": user.full_name, "role": user.role, "token": token}

@router.post("/login")
def login(data: LoginRequest):
    with get_session() as s:
        uc = UserCommands(s)
        t = Tokenizer(s, uc)
        user = uc.get_user_by_login(data.login)
        if not user or not bcrypt.checkpw(data.password.encode(), user.password_hash.encode()):
            raise HTTPException(status_code=401, detail="Неверный логин или пароль")
        token = t.create_token(user.id)
        s.commit()
        return {"user_id":user.id,"login": user.login, "email": user.email, "full_name": user.full_name, "role": user.role, "token": token}

@router.post("/logout")
def logout(authorization: str = Header(...)):
    token = authorization.removeprefix("Bearer ").strip()
    with get_session() as s:
        uc = UserCommands(s)
        user = uc.get_user_by_key(token)
        if user == None:
            raise HTTPException(status_code=401, detail="Токен недействителен")
        uc.remove_token(uc.get_token(token))
        s.commit()
        return {"detail": "Операция выполнена"}

@router.post("/terminate-all-sessions")
def terminate_all_sessions(data: ActionRequest, authorization: str = Header(...)):
    token = authorization.removeprefix("Bearer ").strip()
    with get_session() as s:
        uc = UserCommands(s)
        user = uc.get_user_by_key(token)
        if not user or not bcrypt.checkpw(data.password.encode(), user.password_hash.encode()):
            raise HTTPException(status_code=401, detail="Отказанно")
        uc.remove_all_tokens(user.id)
        s.commit()
        return {"detail": "Операция выполнена"}

@router.post("/change-password") #мб поставить патч. Я не знаю какая между ними разница
def change_password(data: ChagePasswordRequest, authorization: str = Header(...)):
    token = authorization.removeprefix("Bearer ").strip()
    with get_session() as s:
        uc = UserCommands(s)
        t = Tokenizer(s, uc)
        user = uc.get_user_by_key(token)
        if not user or not bcrypt.checkpw(data.old_password.encode(), user.password_hash.encode()):
            raise HTTPException(status_code=401, detail="Отказанно")
        if data.old_password == data.new_password:
            raise HTTPException(status_code=400, detail="пароль не может быть одинаковым")
        password_hash = bcrypt.hashpw(data.new_password.encode(), bcrypt.gensalt()).decode()
        uc.update_user(user, password_hash=password_hash)
        uc.remove_all_tokens(user.id)
        token = t.create_token(user.id)
        s.commit()
        return {"token": token}