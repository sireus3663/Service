from fastapi import APIRouter
from . import categories, items, reviews

router = APIRouter()
router.include_router(categories.router)
router.include_router(items.router)
router.include_router(reviews.router)
