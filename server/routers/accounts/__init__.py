from fastapi import APIRouter
from . import auth, devices, roles

router = APIRouter()
router.include_router(auth.router)
router.include_router(devices.router)
router.include_router(roles.router)
