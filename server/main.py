import socket
import uvicorn
from fastapi import FastAPI, Request
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import JSONResponse
from logger import log_error, log_info, log_warning
from routers.accounts import router as accounts_router
from routers.catalog import router as catalog_router
from routers.orders import router as orders_router
from db import get_session
from storage import get_photo_dir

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
    message = f"{request.method} {request.url.path} -> {response.status_code}"
    if response.status_code >= 500:
        log_error("HTTP", message)
    elif response.status_code >= 400:
        log_warning("HTTP", message)
    else:
        log_info("HTTP", message)
    return response

@app.exception_handler(Exception)
async def global_error_handler(request: Request, exc: Exception):
    log_error("Server", f"Необработанная ошибка {request.method} {request.url.path}: {type(exc).__name__}: {exc}")
    return JSONResponse(status_code=500, content={"detail": "Внутренняя ошибка сервера"})

@app.get("/api/health")
def health():
    return {"status": "ok"}

app.include_router(accounts_router, prefix="/api")
app.include_router(catalog_router, prefix="/api")
app.include_router(orders_router, prefix="/api")

def find_free_port():
    host = "127.0.0.1"
    start_port = 8000
    for port in range(start_port, start_port + 50):
        with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as sock:
            try:
                sock.bind((host, port))
            except OSError:
                continue
            return port
    raise RuntimeError("не удалось найти свободный порт")


def run():
    try:
        get_session() # костыль для инициализации бд до старта сервера. Исправить потом
        get_photo_dir()
        port = find_free_port()
        log_info("Server", f"Запуск сервера на http://127.0.0.1:{port}")
        uvicorn.run("main:app", host="127.0.0.1", port=port, reload=True)
    except BaseException as exc:
        print(f"{type(exc).__name__}: {exc}")
        input("нажмите что нибудь для закрытия программы")


        
if __name__ == "__main__":
    run()
