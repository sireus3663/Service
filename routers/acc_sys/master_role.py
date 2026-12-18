from fastapi import APIRouter, HTTPException, Header
from data_base.CRUD_commands import UserCommands
from db import get_session
from schemas import (
    SpecializationCreate,
    SpecializationUpdate,
    MasterPromoteRequest,
    MasterSpecializationRequest,
)
router = APIRouter(prefix="/role", tags=["Master"])


@router.get("/masters")
def get_masters():
    with get_session() as s:
        uc = UserCommands(s)
        masters = []
        for user in uc.get_users():
            if user.role != "master":
                continue
            masters.append({
                "id": user.id,
                "login": user.login,
                "email": user.email,
                "full_name": user.full_name,
                "phone": user.phone,
                "role": user.role,
                "specializations": [
                    {"id": x.id, "name": x.name}
                    for x in uc.get_specializations_of_master(user.id)
                ],
            })
        return masters


@router.get("/masters/{user_id}")
def get_master(user_id: int):
    with get_session() as s:
        uc = UserCommands(s)
        user = uc.get_user(user_id)
        if not user or user.role != "master":
            raise HTTPException(status_code=404, detail="Мастер не найден")
        return {
            "id": user.id,
            "login": user.login,
            "email": user.email,
            "full_name": user.full_name,
            "phone": user.phone,
            "role": user.role,
            "specializations": [
                {"id": x.id, "name": x.name}
                for x in uc.get_specializations_of_master(user.id)
            ],
        }


@router.get("/specializations")
def get_specializations():
    with get_session() as s:
        uc = UserCommands(s)
        return [{"id": x.id, "name": x.name} for x in uc.get_specializations()]


@router.post("/masters", status_code=201)
def promote_master(data: MasterPromoteRequest, authorization: str = Header(...)):
    token = authorization.removeprefix("Bearer ").strip()
    with get_session() as s:
        uc = UserCommands(s)
        admin = uc.get_user_by_key(token)
        if not admin:
            raise HTTPException(status_code=401, detail="Токен недействителен")
        if admin.role != "admin":
            raise HTTPException(status_code=403, detail="Требуются права администратора")
        user = uc.get_user(data.user_id)
        if not user:
            raise HTTPException(status_code=404, detail="Пользователь не найден")
        if user.role in ("master", "admin"):
            raise HTTPException(status_code=409, detail="Пользователь уже имеет роль master или admin")
        uc.update_user(user, role="master")
        s.commit()
        return {
            "id": user.id,
            "login": user.login,
            "email": user.email,
            "full_name": user.full_name,
            "phone": user.phone,
            "role": user.role,
            "specializations": [
                {"id": x.id, "name": x.name}
                for x in uc.get_specializations_of_master(user.id)
            ],
        }


@router.delete("/masters/{user_id}")
def demote_master(user_id: int, authorization: str = Header(...)):
    token = authorization.removeprefix("Bearer ").strip()
    with get_session() as s:
        uc = UserCommands(s)
        admin = uc.get_user_by_key(token)
        if not admin:
            raise HTTPException(status_code=401, detail="Токен недействителен")
        if admin.role != "admin":
            raise HTTPException(status_code=403, detail="Требуются права администратора")
        user = uc.get_user(user_id)
        if not user or user.role != "master":
            raise HTTPException(status_code=404, detail="Мастер не найден")
        uc.update_user(user, role="client")
        s.commit()
        return {"detail": "Роль мастера снята"}


@router.get("/masters/{user_id}/specializations")
def get_master_specializations(user_id: int):
    with get_session() as s:
        uc = UserCommands(s)
        user = uc.get_user(user_id)
        if not user or user.role != "master":
            raise HTTPException(status_code=404, detail="Мастер не найден")
        return [
            {"id": x.id, "name": x.name}
            for x in uc.get_specializations_of_master(user_id)
        ]


@router.post("/masters/{user_id}/specializations", status_code=201)
def add_master_specialization(user_id: int, data: MasterSpecializationRequest, authorization: str = Header(...)):
    token = authorization.removeprefix("Bearer ").strip()
    with get_session() as s:
        uc = UserCommands(s)
        admin = uc.get_user_by_key(token)
        if not admin:
            raise HTTPException(status_code=401, detail="Токен недействителен")
        if admin.role != "admin":
            raise HTTPException(status_code=403, detail="Требуются права администратора")
        user = uc.get_user(user_id)
        if not user or user.role != "master":
            raise HTTPException(status_code=404, detail="Мастер не найден")
        if not uc.get_specialization(data.specialization_id):
            raise HTTPException(status_code=404, detail="Специализация не найдена")
        if uc.get_master_specialization(user_id, data.specialization_id):
            raise HTTPException(status_code=409, detail="Специализация уже назначена")
        uc.add_master_specialization(user_id, data.specialization_id)
        s.commit()
        return [
            {"id": x.id, "name": x.name}
            for x in uc.get_specializations_of_master(user_id)
        ]


@router.delete("/masters/{user_id}/specializations/{specialization_id}")
def remove_master_specialization(user_id: int, specialization_id: int, authorization: str = Header(...)):
    token = authorization.removeprefix("Bearer ").strip()
    with get_session() as s:
        uc = UserCommands(s)
        admin = uc.get_user_by_key(token)
        if not admin:
            raise HTTPException(status_code=401, detail="Токен недействителен")
        if admin.role != "admin":
            raise HTTPException(status_code=403, detail="Требуются права администратора")
        user = uc.get_user(user_id)
        if not user or user.role != "master":
            raise HTTPException(status_code=404, detail="Мастер не найден")
        if not uc.get_master_specialization(user_id, specialization_id):
            raise HTTPException(status_code=404, detail="Специализация не назначена")
        uc.remove_master_specialization(user_id, specialization_id)
        s.commit()
        return [
            {"id": x.id, "name": x.name}
            for x in uc.get_specializations_of_master(user_id)
        ]


@router.post("/specializations", status_code=201)
def create_specialization(data: SpecializationCreate, authorization: str = Header(...)):
    token = authorization.removeprefix("Bearer ").strip()
    with get_session() as s:
        uc = UserCommands(s)
        admin = uc.get_user_by_key(token)
        if not admin:
            raise HTTPException(status_code=401, detail="Токен недействителен")
        if admin.role != "admin":
            raise HTTPException(status_code=403, detail="Требуются права администратора")
        if any(x.name == data.name for x in uc.get_specializations()):
            raise HTTPException(status_code=409, detail="Специализация уже существует")
        spec = uc.create_specialization(data.name)
        s.commit()
        return {"id": spec.id, "name": spec.name}


@router.patch("/specializations/{specialization_id}")
def update_specialization(specialization_id: int, data: SpecializationUpdate, authorization: str = Header(...)):
    token = authorization.removeprefix("Bearer ").strip()
    with get_session() as s:
        uc = UserCommands(s)
        admin = uc.get_user_by_key(token)
        if not admin:
            raise HTTPException(status_code=401, detail="Токен недействителен")
        if admin.role != "admin":
            raise HTTPException(status_code=403, detail="Требуются права администратора")
        spec = uc.get_specialization(specialization_id)
        if not spec:
            raise HTTPException(status_code=404, detail="Специализация не найдена")
        fields = data.model_dump(exclude_unset=True)
        if not fields:
            raise HTTPException(status_code=400, detail="Нет полей для изменения")
        if "name" in fields and any(x.id != spec.id and x.name == fields["name"] for x in uc.get_specializations()):
            raise HTTPException(status_code=409, detail="Специализация уже существует")
        uc.update_specialization(spec, **fields)
        s.commit()
        return {"id": spec.id, "name": spec.name}


@router.delete("/specializations/{specialization_id}")
def delete_specialization(specialization_id: int, authorization: str = Header(...)):
    token = authorization.removeprefix("Bearer ").strip()
    with get_session() as s:
        uc = UserCommands(s)
        admin = uc.get_user_by_key(token)
        if not admin:
            raise HTTPException(status_code=401, detail="Токен недействителен")
        if admin.role != "admin":
            raise HTTPException(status_code=403, detail="Требуются права администратора")
        spec = uc.get_specialization(specialization_id)
        if not spec:
            raise HTTPException(status_code=404, detail="Специализация не найдена")
        for master in uc.get_masters_by_specialization(specialization_id):
            uc.remove_master_specialization(master.id, specialization_id)
        uc.delete_specialization(spec)
        s.commit()
        return {"detail": "Специализация удалена"}
