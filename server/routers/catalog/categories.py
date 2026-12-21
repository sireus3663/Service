from fastapi import APIRouter, HTTPException, Header
from auth_helper import require_roles
from data_base.CRUD_commands import CatalogCommands
from db import get_session
from logger import log_info
from routers.catalog.schemas import CategoryCreate, CategoryUpdate
from routers.catalog.common import _category_exists, category_dict

router = APIRouter(tags=["Catalog"])

# --- Категории ---

@router.get("/catalog/categories")
def get_categories():
    with get_session() as s:
        cats = CatalogCommands(s).get_categories()
        return [category_dict(c) for c in cats]

@router.post("/catalog/categories", status_code=201)
def create_category(data: CategoryCreate, authorization: str | None = Header(default=None)):
    name = data.name.strip()
    if not name:
        raise HTTPException(status_code=400, detail="Название категории не может быть пустым")
    with get_session() as s:
        admin = require_roles(s, authorization, ("admin",))
        cc = CatalogCommands(s)
        if _category_exists(s, name):
            raise HTTPException(status_code=409, detail="Категория с таким названием уже существует")
        cat = cc.create_category(name, data.description.strip())
        s.commit()
        log_info("Catalog", f"Администратор {admin.login} создал категорию {cat.name}")
        return category_dict(cat)

@router.put("/catalog/categories/{category_id}")
def update_category(category_id: int, data: CategoryUpdate, authorization: str | None = Header(default=None)):
    with get_session() as s:
        admin = require_roles(s, authorization, ("admin",))
        cc = CatalogCommands(s)
        cat = cc.get_category(category_id)
        if cat is None:
            raise HTTPException(status_code=404, detail="Категория не найдена")
        fields = data.model_dump(exclude_none=True)
        if "name" in fields:
            fields["name"] = fields["name"].strip()
            if not fields["name"]:
                raise HTTPException(status_code=400, detail="Название категории не может быть пустым")
            if _category_exists(s, fields["name"], exclude_id=cat.id):
                raise HTTPException(status_code=409, detail="Категория с таким названием уже существует")
        if "description" in fields:
            fields["description"] = fields["description"].strip()
        if fields:
            cc.update_category(cat, **fields)
            s.commit()
            log_info("Catalog", f"Администратор {admin.login} изменил категорию {cat.id}")
        return category_dict(cat)

@router.delete("/catalog/categories/{category_id}")
def delete_category(category_id: int, authorization: str | None = Header(default=None)):
    with get_session() as s:
        admin = require_roles(s, authorization, ("admin",))
        cc = CatalogCommands(s)
        cat = cc.get_category(category_id)
        if cat is None:
            raise HTTPException(status_code=404, detail="Категория не найдена")
        if len(cat.items) > 0:
            raise HTTPException(status_code=400, detail="Нельзя удалить категорию, в ней есть позиции каталога")
        cc.delete_category(cat)
        s.commit()
        log_info("Catalog", f"Администратор {admin.login} удалил категорию {category_id}")
        return {"message": f"Категория {category_id} удалена"}
