from fastapi import APIRouter, Header, HTTPException
from auth_helper import get_token_user, require_roles
from data_base.CRUD_commands import CatalogCommands, OrderCommands, ReviewCommands, UserCommands
from db import get_session
from logger import log_info
from catalog_system.schemas import (
    CatalogItemCreate,
    CatalogItemUpdate,
    CategoryCreate,
    CategoryUpdate,
    ReviewCreate,
    ReviewUpdate,
    StockUpdate,
)
router = APIRouter(tags=["Catalog"])

SERVICE_TYPES = ["service", "услуга"]
PART_TYPES = ["part", "запчасть", "запчасти"]
ALL_TYPES = SERVICE_TYPES + PART_TYPES
SORT_OPTIONS = ["price_asc", "price_desc", "rating_desc", "name_asc"]

def _norm(value: str | None) -> str:
    return (value or "").strip().lower()

def _matches_type(item_type: str | None, filter_type: str) -> bool:
    t = _norm(item_type)
    f = _norm(filter_type)
    if f in SERVICE_TYPES:
        return t in SERVICE_TYPES
    if f in PART_TYPES:
        return t in PART_TYPES
    return t == f

def _category_exists(session, name: str, exclude_id: int | None = None) -> bool:
    target = _norm(name)
    for cat in CatalogCommands(session).get_categories():
        if exclude_id is not None and cat.id == exclude_id:
            continue
        if _norm(cat.name) == target:
            return True
    return False

def category_dict(cat):
    return {
        "id": cat.id,
        "name": cat.name,
        "description": cat.description,
        "items_count": len(cat.items),
    }

def review_dict(rev):
    client_name = rev.client.full_name if rev.client is not None else ""
    master_name = rev.master.full_name if rev.master is not None else ""
    item_name = rev.item.name if rev.item is not None else ""
    return {
        "id": rev.id,
        "order_id": rev.order_id,
        "user_id": rev.user_id,
        "client_name": client_name,
        "catalog_item_id": rev.catalog_item_id,
        "item_name": item_name,
        "master_id": rev.master_id,
        "master_name": master_name,
        "rating": rev.rating,
        "review_text": rev.review_text,
        "created_at": rev.created_at,
    }

def item_summary(item):
    category_name = item.category.name if item.category is not None else ""
    return {
        "id": item.id,
        "name": item.name,
        "item_type": item.item_type,
        "category_id": item.category_id,
        "category_name": category_name,
        "description": item.description,
        "price": float(item.price),
        "lead_time": item.lead_time,
        "stock_qty": item.stock_qty,
        "photo_url": item.photo_url,
        "average_rating": item.average_rating,
    }

def item_details(item, reviews):
    data = item_summary(item)
    data["reviews"] = [review_dict(r) for r in reviews]
    return data

def _recalc_rating(session, item):
    reviews = ReviewCommands(session).get_reviews_by_item(item.id)
    avg = 0.0 if len(reviews) == 0 else round(sum(r.rating for r in reviews) / len(reviews), 2)
    CatalogCommands(session).update_catalog_item(item, average_rating=avg)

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
        log_info("Catalog", f"{admin.login} создал категорию '{cat.name}'")
        return category_dict(cat)

@router.put("/catalog/categories/{category_id}")
def update_category(category_id: int, data: CategoryUpdate, authorization: str | None = Header(default=None)):
    with get_session() as s:
        require_roles(s, authorization, ("admin",))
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
        log_info("Catalog", f"{admin.login} удалил категорию id={category_id}")
        return {"message": f"Категория {category_id} удалена"}

@router.get("/catalog/reviews/my")
def get_my_reviews(authorization: str | None = Header(default=None)):
    with get_session() as s:
        user = get_token_user(s, authorization)
        reviews = ReviewCommands(s).get_reviews_by_user(user.id)
        return [review_dict(r) for r in reviews]

@router.get("/catalog/reviews/user/{user_id}")
def get_user_reviews(user_id: int, authorization: str | None = Header(default=None)):
    with get_session() as s:
        user = get_token_user(s, authorization)
        if user.id != user_id and user.role != "admin":
            raise HTTPException(status_code=403, detail="Недостаточно прав")
        if UserCommands(s).get_user(user_id) is None:
            raise HTTPException(status_code=404, detail="Пользователь не найден")
        reviews = ReviewCommands(s).get_reviews_by_user(user_id)
        return [review_dict(r) for r in reviews]

@router.put("/catalog/reviews/{review_id}")
def update_item_review(review_id: int, data: ReviewUpdate, authorization: str | None = Header(default=None)):
    with get_session() as s:
        user = get_token_user(s, authorization)
        rc = ReviewCommands(s)
        review = rc.get_review(review_id)
        if review is None:
            raise HTTPException(status_code=404, detail="Отзыв не найден")
        if review.user_id != user.id and user.role != "admin":
            raise HTTPException(status_code=403, detail="Нельзя редактировать чужой отзыв")
        fields = data.model_dump(exclude_none=True)
        if "review_text" in fields:
            fields["review_text"] = fields["review_text"].strip()
            if not fields["review_text"]:
                raise HTTPException(status_code=400, detail="Текст отзыва не может быть пустым")
        if fields:
            rc.update_review(review, **fields)
            item = CatalogCommands(s).get_catalog_item(review.catalog_item_id)
            if item is not None:
                _recalc_rating(s, item)
            s.commit()
        return review_dict(review)

@router.delete("/catalog/reviews/{review_id}")
def delete_item_review(review_id: int, authorization: str | None = Header(default=None)):
    with get_session() as s:
        user = get_token_user(s, authorization)
        rc = ReviewCommands(s)
        review = rc.get_review(review_id)
        if review is None:
            raise HTTPException(status_code=404, detail="Отзыв не найден")
        if review.user_id != user.id and user.role != "admin":
            raise HTTPException(status_code=403, detail="Нельзя удалить чужой отзыв")
        item = CatalogCommands(s).get_catalog_item(review.catalog_item_id)
        rc.delete_review(review)
        s.flush()
        if item is not None:
            _recalc_rating(s, item)
        s.commit()
        return {"message": f"Отзыв {review_id} удален"}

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
            photo_url=data.photo_url.strip(),
            average_rating=0,
            stock_qty=data.stock_qty,
        )
        s.commit()
        log_info("Catalog", f"{admin.login} добавил позицию '{item.name}' (id={item.id})")
        return item_summary(item)

@router.put("/catalog/{item_id}")
def update_catalog_item(item_id: int, data: CatalogItemUpdate, authorization: str | None = Header(default=None)):
    with get_session() as s:
        require_roles(s, authorization, ("admin",))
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
        for key in ("description", "lead_time", "photo_url"):
            if key in fields:
                fields[key] = fields[key].strip()
        if fields:
            cc.update_catalog_item(item, **fields)
            s.commit()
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
        log_info("Catalog", f"{admin.login} обновил остаток id={item_id} -> {data.stock_qty}")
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
        cc.delete_catalog_item(item)
        s.commit()
        log_info("Catalog", f"{admin.login} удалил позицию id={item_id}")
        return {"message": f"Позиция {item_id} удалена"}

@router.get("/catalog/{item_id}/reviews")
def get_item_reviews(item_id: int):
    with get_session() as s:
        if CatalogCommands(s).get_catalog_item(item_id) is None:
            raise HTTPException(status_code=404, detail="Позиция каталога не найдена")
        reviews = ReviewCommands(s).get_reviews_by_item(item_id)
        return [review_dict(r) for r in reviews]

@router.post("/catalog/{item_id}/reviews", status_code=201)
def create_item_review(item_id: int, data: ReviewCreate, authorization: str | None = Header(default=None)):
    text = data.review_text.strip()
    if not text:
        raise HTTPException(status_code=400, detail="Текст отзыва не может быть пустым")
    with get_session() as s:
        user = get_token_user(s, authorization)
        cc = CatalogCommands(s)
        uc = UserCommands(s)
        rc = ReviewCommands(s)
        item = cc.get_catalog_item(item_id)
        if item is None:
            raise HTTPException(status_code=404, detail="Позиция каталога не найдена")
        if data.order_id is not None:
            order = OrderCommands(s).get_order(data.order_id)
            if order is None:
                raise HTTPException(status_code=404, detail="Заявка не найдена")
            if order.user_id != user.id and user.role != "admin":
                raise HTTPException(status_code=400, detail="Заявка принадлежит другому пользователю")
        if data.master_id is not None:
            master = uc.get_user(data.master_id)
            if master is None:
                raise HTTPException(status_code=404, detail="Мастер не найден")
            if master.role != "master":
                raise HTTPException(status_code=400, detail="Указанный пользователь не является мастером")
        review = rc.create_review(
            user_id=user.id,
            catalog_item_id=item_id,
            rating=data.rating,
            review_text=text,
            order_id=data.order_id,
            master_id=data.master_id,
        )
        _recalc_rating(s, item)
        s.commit()
        log_info("Catalog", f"{user.login} оставил отзыв (rating={data.rating}) к item_id={item_id}")
        return review_dict(review)