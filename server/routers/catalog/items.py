from fastapi import APIRouter, HTTPException, Header
from auth_helper import require_roles
from data_base.CRUD_commands import CatalogCommands, PhotoCommands, ReviewCommands
from db import get_session
from logger import log_info
from routers.catalog.schemas import CatalogItemCreate, CatalogItemUpdate, StockUpdate
from storage import delete_photo_file
from routers.catalog.common import (
    ALL_TYPES,
    PART_TYPES,
    SORT_OPTIONS,
    _matches_type,
    _norm,
    item_summary,
    item_details,
    _recalc_rating,
)

router = APIRouter(tags=["Catalog"])

@router.get("/catalog")
def get_catalog(
    search: str | None = None,
    category_id: int | None = None,
    item_type: str | None = None,
    min_price: float | None = None,
    max_price: float | None = None,
    in_stock: bool | None = None,
    sort_by: str | None = None,
):
    if min_price is not None and max_price is not None and min_price > max_price:
        raise HTTPException(status_code=400, detail="Минимальная цена не может быть больше максимальной")
    if sort_by is not None and sort_by not in SORT_OPTIONS:
        raise HTTPException(status_code=400, detail=f"Некорректная сортировка. Доступно: {', '.join(SORT_OPTIONS)}")
    with get_session() as s:
        items = CatalogCommands(s).get_catalog_items()
        result = []
        query = search.strip().lower() if search else None
        for item in items:
            if category_id is not None and item.category_id != category_id:
                continue
            if item_type and not _matches_type(item.item_type, item_type):
                continue
            if query:
                name_match = query in (item.name or "").lower()
                desc_match = query in (item.description or "").lower()
                if not (name_match or desc_match):
                    continue
            price = float(item.price)
            if min_price is not None and price < min_price:
                continue
            if max_price is not None and price > max_price:
                continue
            if in_stock is True and (item.stock_qty or 0) <= 0:
                continue
            result.append(item)

        if sort_by == "price_asc":
            result.sort(key=lambda i: float(i.price))
        elif sort_by == "price_desc":
            result.sort(key=lambda i: float(i.price), reverse=True)
        elif sort_by == "rating_desc":
            result.sort(key=lambda i: i.average_rating or 0, reverse=True)
        elif sort_by == "name_asc":
            result.sort(key=lambda i: (i.name or "").lower())
        return [item_summary(i) for i in result]

@router.get("/catalog/{item_id}")
def get_catalog_item(item_id: int):
    with get_session() as s:
        item = CatalogCommands(s).get_catalog_item(item_id)
        if item is None:
            raise HTTPException(status_code=404, detail="Позиция каталога не найдена")
        reviews = ReviewCommands(s).get_reviews_by_item(item_id)
        return item_details(item, reviews)

@router.post("/catalog", status_code=201)
def create_catalog_item(data: CatalogItemCreate, authorization: str | None = Header(default=None)):
    name = data.name.strip()
    if not name:
        raise HTTPException(status_code=400, detail="Название позиции не может быть пустым")
    if _norm(data.item_type) not in ALL_TYPES:
        raise HTTPException(status_code=400, detail="Тип позиции должен быть service или part")
    with get_session() as s:
        admin = require_roles(s, authorization, ("admin",))
        cc = CatalogCommands(s)
        if cc.get_category(data.category_id) is None:
            raise HTTPException(status_code=404, detail="Категория не найдена")
        item = cc.create_catalog_item(
            name=name,
            item_type=data.item_type.strip(),
            category_id=data.category_id,
            description=data.description.strip(),
            price=data.price,
            lead_time=data.lead_time.strip(),
            average_rating=0,
            stock_qty=data.stock_qty,
        )
        s.commit()
        log_info("Catalog", f"Администратор {admin.login} создал позицию {item.name}")
        return item_summary(item)

@router.put("/catalog/{item_id}")
def update_catalog_item(item_id: int, data: CatalogItemUpdate, authorization: str | None = Header(default=None)):
    with get_session() as s:
        admin = require_roles(s, authorization, ("admin",))
        cc = CatalogCommands(s)
        item = cc.get_catalog_item(item_id)
        if item is None:
            raise HTTPException(status_code=404, detail="Позиция каталога не найдена")
        fields = data.model_dump(exclude_none=True)
        if "name" in fields:
            fields["name"] = fields["name"].strip()
            if not fields["name"]:
                raise HTTPException(status_code=400, detail="Название позиции не может быть пустым")
        if "item_type" in fields:
            fields["item_type"] = fields["item_type"].strip()
            if _norm(fields["item_type"]) not in ALL_TYPES:
                raise HTTPException(status_code=400, detail="Тип позиции должен быть service или part")
        if "category_id" in fields and cc.get_category(fields["category_id"]) is None:
            raise HTTPException(status_code=404, detail="Категория не найдена")
        for key in ("description", "lead_time"):
            if key in fields:
                fields[key] = fields[key].strip()
        if fields:
            cc.update_catalog_item(item, **fields)
            s.commit()
            log_info("Catalog", f"Администратор {admin.login} изменил позицию {item.id}")
        return item_summary(item)

@router.patch("/catalog/{item_id}/stock")
def update_item_stock(item_id: int, data: StockUpdate, authorization: str | None = Header(default=None)):
    with get_session() as s:
        admin = require_roles(s, authorization, ("admin",))
        cc = CatalogCommands(s)
        item = cc.get_catalog_item(item_id)
        if item is None:
            raise HTTPException(status_code=404, detail="Позиция каталога не найдена")
        if _norm(item.item_type) not in PART_TYPES:
            raise HTTPException(status_code=400, detail="Остаток на складе можно менять только у запчастей")
        cc.update_catalog_item(item, stock_qty=data.stock_qty)
        s.commit()
        log_info("Catalog", f"Администратор {admin.login} изменил остаток позиции {item.id} на {data.stock_qty}")
        return item_summary(item)

@router.delete("/catalog/{item_id}")
def delete_catalog_item(item_id: int, authorization: str | None = Header(default=None)):
    with get_session() as s:
        admin = require_roles(s, authorization, ("admin",))
        cc = CatalogCommands(s)
        item = cc.get_catalog_item(item_id)
        if item is None:
            raise HTTPException(status_code=404, detail="Позиция каталога не найдена")
        if len(item.order_items) > 0:
            raise HTTPException(status_code=400, detail="Нельзя удалить позицию, она используется в заявках")
        for rev in list(item.reviews):
            ReviewCommands(s).delete_review(rev)
        pc = PhotoCommands(s)
        photo_files = []
        for photo in list(item.photos):
            photo_files.append(photo.file_path)
            pc.delete_photo(photo)
        cc.delete_catalog_item(item)
        s.commit()
        for file_path in photo_files:
            delete_photo_file(file_path)
        log_info("Catalog", f"Администратор {admin.login} удалил позицию {item_id}")
        return {"message": f"Позиция {item_id} удалена"}
