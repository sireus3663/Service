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

class DeviceCreateRequest(BaseModel):
    device_type: str
    model: str
    serial_number: str

class DeviceUpdateRequest(BaseModel):
    device_type: str | None = None
    model: str | None = None
    serial_number: str | None = None

class OrderCreate(BaseModel):
    user_id: int
    device_id: int
    malfunction: str

class OrderStatusUpdate(BaseModel):
    status_id: int
    master_id: int | None = None
    
class ActionRequest(BaseModel):
    password: str

class ChagePasswordRequest(BaseModel):
    old_password: str
    new_password: str

class SpecializationCreate(BaseModel):
    name: str

class SpecializationUpdate(BaseModel):
    name: str | None = None

class MasterPromoteRequest(BaseModel):
    user_id: int

class MasterSpecializationRequest(BaseModel):
    specialization_id: int