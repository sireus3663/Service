from fastapi import APIRouter
from . import categories, items, photos, reviews

router = APIRouter()
router.include_router(categories.router)
router.include_router(items.router)
router.include_router(photos.router)
router.include_router(reviews.router)
