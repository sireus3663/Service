from pydantic import BaseModel

class RegisterRequest(BaseModel):
    login: str
    email: str
    password: str
    full_name: str
    phone: str = ""

class LoginRequest(BaseModel):
    login: str
    password: str

class DeviceCreate(BaseModel):
    user_id: int
    device_type: str
    model: str
    serial_number: str

class OrderCreate(BaseModel):
    user_id: int
    device_id: int
    malfunction: str

class OrderStatusUpdate(BaseModel):
    status_id: int
    master_id: int | None = None