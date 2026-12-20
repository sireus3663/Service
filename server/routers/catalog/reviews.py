from fastapi import APIRouter, HTTPException, Header
from auth_helper import get_token_user
from data_base.CRUD_commands import CatalogCommands, OrderCommands, ReviewCommands, UserCommands
from db import get_session
from logger import log_info
from routers.catalog.schemas import ReviewCreate, ReviewUpdate
from routers.catalog.common import review_dict, _recalc_rating

router = APIRouter(tags=["Catalog"])

# --- Отзывы (статические пути выше /catalog/{item_id}) ---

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
            raise HTTPException(status_code=403, detail="Отказано в доступе")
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
            raise HTTPException(status_code=403, detail="Чужой отзыв")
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
            log_info("Catalog", f"Пользователь {user.login} изменил отзыв {review.id}")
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
            raise HTTPException(status_code=403, detail="Чужой отзыв")
        item = CatalogCommands(s).get_catalog_item(review.catalog_item_id)
        rc.delete_review(review)
        s.flush()
        if item is not None:
            _recalc_rating(s, item)
        s.commit()
        log_info("Catalog", f"Пользователь {user.login} удалил отзыв {review_id}")
        return {"message": f"Отзыв {review_id} удален"}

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
        log_info("Catalog", f"Пользователь {user.login} оставил отзыв {review.id} на позицию {item_id}")
        return review_dict(review)
