from pydantic import BaseModel, Field

class OrderCreate(BaseModel):
    user_id: int 
    device_id: int
    malfunction: str = Field(min_length=1)
    
class OrderStatusUpdate(BaseModel):
    status_id: int
    master_id: int | None = None
    
class OrderItemAdd(BaseModel):
    catalog_item_id: int
    quantity: int = Field(default=1, ge=1)
    
