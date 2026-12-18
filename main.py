from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware
from routers import auth, catalog, orders
from routers.acc_sys import device, master_role
app = FastAPI(title="Сервисный центр API")
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_methods=["*"],
    allow_headers=["*"],
)

@app.get("/api/health")
def health():
    return {"status": "ok"}

app.include_router(auth.router, prefix="/api")
app.include_router(catalog.router, prefix="/api")
app.include_router(orders.router, prefix="/api")
app.include_router(device.router, prefix="/api")
app.include_router(master_role.router, prefix="/api")

if __name__ == "__main__":
    import uvicorn
    uvicorn.run("main:app", host="127.0.0.1", port=8000, reload=True)