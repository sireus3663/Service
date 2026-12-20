import uvicorn
from fastapi import FastAPI, Request
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import JSONResponse
from routers import auth
from routers.acc_sys import device, master_role
from catalog_system.router import router as catalog_router
from order_system.router import router as orders_router
from logger import log_error, log_info, log_warning
app = FastAPI(title="Сервисный центр API")
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_methods=["*"],
    allow_headers=["*"],
)

@app.middleware("http")
async def log_requests(request: Request, call_next):
    response = await call_next(request)
    msg = f"{request.method} {request.url.path} -> {response.status_code}"
    if response.status_code >= 500:
        log_error("HTTP", msg)
    elif response.status_code >= 400:
        log_warning("HTTP", msg)
    else:
        log_info("HTTP", msg)
    return response

@app.exception_handler(Exception)
async def global_error_handler(request: Request, exc: Exception):
    log_error("Server", f"Ошибка на {request.method} {request.url.path}: {exc}")
    return JSONResponse(status_code=500, content={"detail": "Внутренняя ошибка сервера"})

@app.get("/api/health", tags=["System"])
def health():
    return {"status": "ok"}

app.include_router(auth.router, prefix="/api")
app.include_router(device.router, prefix="/api")
app.include_router(master_role.router, prefix="/api")
app.include_router(catalog_router, prefix="/api")
app.include_router(orders_router, prefix="/api")

if __name__ == "__main__":
    log_info("Server", "Запуск сервера на http://127.0.0.1:8000")
    uvicorn.run("main:app", host="127.0.0.1", port=8000, reload=True)