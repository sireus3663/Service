from fastapi import HTTPException
from data_base.CRUD_commands import UserCommands
from logger import log_warning


def get_token_user(session, authorization: str | None):
    if not authorization:
        log_warning("Auth", "Запрос без заголовка Authorization")
        raise HTTPException(status_code=401, detail="Требуется авторизация")
    token = authorization.removeprefix("Bearer ").strip()
    if not token:
        raise HTTPException(status_code=401, detail="Токен недействителен")
    user = UserCommands(session).get_user_by_key(token)
    if user is None:
        log_warning("Auth", "Передан недействительный токен")
        raise HTTPException(status_code=401, detail="Токен недействителен")
    return user


def require_roles(session, authorization: str | None, roles: tuple[str, ...]):
    user = get_token_user(session, authorization)
    if user.role not in roles:
        log_warning("Auth", f"Отказ в доступе для {user.login} (role={user.role}, нужно {roles})")
        raise HTTPException(status_code=403, detail="Недостаточно прав")
    return user
