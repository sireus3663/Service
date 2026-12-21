from fastapi import APIRouter
from . import statuses, orders

router = APIRouter()
router.include_router(statuses.router)
router.include_router(orders.router)
