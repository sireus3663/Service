from pydantic import BaseModel, Field

class OrderCreate(BaseModel):
    device_id: int
    malfunction: str = Field(min_length=1)

class OrderStatusUpdate(BaseModel):
    status_id: int
    master_id: int | None = None

class OrderItemAdd(BaseModel):
    catalog_item_id: int
    quantity: int = Field(default=1, ge=1)

class StatusCreate(BaseModel):
    name: str = Field(min_length=1)
    sort_order: int = 0

class StatusUpdate(BaseModel):
    name: str | None = None
    sort_order: int | None = None
