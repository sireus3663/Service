from fastapi import APIRouter, HTTPException
from data_base.CRUD_commands import CatalogCommands, ReviewCommands
from db import get_session
router = APIRouter(prefix="/catalog", tags=["Catalog"])

@router.get("")
def get_catalog(search: str | None = None, category_id: int | None = None, item_type: str | None = None):
    with get_session() as s:
        cc = CatalogCommands(s)
        if search:
            items = cc.search_catalog_items(search)
        elif category_id is not None:
            items = cc.get_catalog_items_by_category(category_id)
        elif item_type:
            items = cc.get_catalog_items_by_type(item_type)
        else:
            items = cc.get_catalog_items()
        return [
            {
                "id": i.id,
                "name": i.name,
                "item_type": i.item_type,
                "category_id": i.category_id,
                "description": i.description,
                "price": float(i.price),
                "lead_time": i.lead_time,
                "stock_qty": i.stock_qty,
                "average_rating": i.average_rating,
            }
            for i in items
        ]

@router.get("/categories")
def get_categories():
    with get_session() as s:
        cats = CatalogCommands(s).get_categories()
        return [{"id": c.id, "name": c.name, "description": c.description} for c in cats]

@router.get("/{item_id}")
def get_item(item_id: int):
    with get_session() as s:
        item = CatalogCommands(s).get_catalog_item(item_id)
        if not item:
            raise HTTPException(status_code=404, detail="Позиция не найдена")
        reviews = ReviewCommands(s).get_reviews_by_item(item_id)
        return {
            "id": item.id,
            "name": item.name,
            "item_type": item.item_type,
            "price": float(item.price),
            "description": item.description,
            "stock_qty": item.stock_qty,
            "average_rating": item.average_rating,
            "reviews": [{"id": r.id, "rating": r.rating, "review_text": r.review_text} for r in reviews],
        }