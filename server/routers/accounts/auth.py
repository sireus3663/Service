import bcrypt
from fastapi import APIRouter, HTTPException, Header
from auth_helper import get_token_user, require_roles
from data_base.CRUD_commands import UserCommands
from db import get_session
from logger import log_info, log_warning
from routers.accounts.schemas import LoginRequest, RegisterRequest, ActionRequest, ChagePasswordRequest, ChangeNameRequest
from routers.accounts.tokenizer import Tokenizer

router = APIRouter(prefix="/auth", tags=["Auth"])


def _check_password(password: str, password_hash: str) -> bool:
    if not password_hash:
        return False
    try:
        return bcrypt.checkpw(password.encode(), password_hash.encode())
    except ValueError:
        return False


@router.post("/register", status_code=201)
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
        log_info("Auth", f"Регистрация пользователя {user.login}")
        return {"user_id": user.id, "login": user.login, "email": user.email, "full_name": user.full_name, "role": user.role, "token": token}


@router.post("/login")
def login(data: LoginRequest):
    with get_session() as s:
        uc = UserCommands(s)
        t = Tokenizer(s, uc)
        user = uc.get_user_by_login(data.login)
        if not user or not _check_password(data.password, user.password_hash):
            log_warning("Auth", f"Неудачный вход для логина {data.login}")
            raise HTTPException(status_code=401, detail="Неверный логин или пароль")
        token = t.create_token(user.id)
        s.commit()
        log_info("Auth", f"Успешный вход {user.login} ({user.role})")
        return {"user_id": user.id, "login": user.login, "email": user.email, "full_name": user.full_name, "role": user.role, "token": token}


@router.get("/me")
def get_me(authorization: str | None = Header(default=None)):
    with get_session() as s:
        user = get_token_user(s, authorization)
        return {
            "id": user.id,
            "login": user.login,
            "email": user.email,
            "full_name": user.full_name,
            "phone": user.phone,
            "role": user.role,
            "created_at": user.created_at,
        }


@router.get("/users")
def get_users(authorization: str | None = Header(default=None)):
    with get_session() as s:
        require_roles(s, authorization, ("admin",))
        users = UserCommands(s).get_users()
        return [
            {
                "id": u.id,
                "login": u.login,
                "email": u.email,
                "full_name": u.full_name,
                "phone": u.phone,
                "role": u.role,
                "created_at": u.created_at,
            }
            for u in users
        ]


@router.post("/logout")
def logout(authorization: str | None = Header(default=None)):
    token = authorization.removeprefix("Bearer ").strip() if authorization else ""
    with get_session() as s:
        user = get_token_user(s, authorization)
        uc = UserCommands(s)
        uc.remove_token(uc.get_token(token))
        s.commit()
        log_info("Auth", f"Выход пользователя {user.login}")
        return {"detail": "Операция выполнена"}


@router.post("/terminate-all-sessions")
def terminate_all_sessions(data: ActionRequest, authorization: str | None = Header(default=None)):
    with get_session() as s:
        user = get_token_user(s, authorization)
        if not _check_password(data.password, user.password_hash):
            raise HTTPException(status_code=401, detail="Отказанно")
        UserCommands(s).remove_all_tokens(user.id)
        s.commit()
        return {"detail": "Операция выполнена"}


@router.post("/change-password")
def change_password(data: ChagePasswordRequest, authorization: str | None = Header(default=None)):
    with get_session() as s:
        user = get_token_user(s, authorization)
        if not _check_password(data.old_password, user.password_hash):
            raise HTTPException(status_code=401, detail="Отказанно")
        if data.old_password == data.new_password:
            raise HTTPException(status_code=400, detail="пароль не может быть одинаковым")
        uc = UserCommands(s)
        t = Tokenizer(s, uc)
        password_hash = bcrypt.hashpw(data.new_password.encode(), bcrypt.gensalt()).decode()
        uc.update_user(user, password_hash=password_hash)
        uc.remove_all_tokens(user.id)
        token = t.create_token(user.id)
        s.commit()
        return {"token": token}


@router.post("/change-name")
def change_name(data: ChangeNameRequest, authorization: str | None = Header(default=None)):
    with get_session() as s:
        user = get_token_user(s, authorization)
        full_name = data.full_name.strip()
        if not full_name:
            raise HTTPException(status_code=400, detail="ФИО не может быть пустым")
        if len(full_name) > 150:
            raise HTTPException(status_code=400, detail="ФИО слишком длинное")
        uc = UserCommands(s)
        uc.update_user(user, full_name=full_name)
        s.commit()
        log_info("Auth", f"Изменение ФИО пользователя {user.login}")
        return {"full_name": user.full_name}
