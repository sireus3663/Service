from data_base.CRUD_commands import CatalogCommands, ReviewCommands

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

def photo_dict(photo):
    return {
        "id": photo.id,
        "url": f"/api/catalog/photo/{photo.id}",
    }


def item_summary(item):
    category_name = item.category.name if item.category is not None else ""
    photo_list = [photo_dict(p) for p in sorted(item.photos, key=lambda p: p.id)]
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
        "photo_url": photo_list[0]["url"] if photo_list else "",
        "photos": photo_list,
        "average_rating": item.average_rating,
    }

def item_details(item, reviews):
    data = item_summary(item)
    data["reviews"] = [review_dict(r) for r in reviews]
    return data

def _recalc_rating(session, item):
    reviews = ReviewCommands(session).get_reviews_by_item(item.id)
    if len(reviews) == 0:
        avg = 0.0
    else:
        avg = round(sum(r.rating for r in reviews) / len(reviews), 2)
    CatalogCommands(session).update_catalog_item(item, average_rating=avg)
