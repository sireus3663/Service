from pydantic import BaseModel, Field

class CategoryCreate(BaseModel):
    name: str = Field(min_length=1)
    description: str = ""

class CategoryUpdate(BaseModel):
    name: str | None = None
    description: str | None = None

class CatalogItemCreate(BaseModel):
    name: str = Field(min_length=1)
    item_type: str
    category_id: int
    description: str = ""
    price: float = Field(ge=0)
    lead_time: str = ""
    stock_qty: int = Field(default=0, ge=0)
    photo_url: str = ""

class CatalogItemUpdate(BaseModel):
    name: str | None = None
    item_type: str | None = None
    category_id: int | None = None
    description: str | None = None
    price: float | None = Field(default=None, ge=0)
    lead_time: str | None = None
    stock_qty: int | None = Field(default=None, ge=0)
    photo_url: str | None = None

class StockUpdate(BaseModel):
    stock_qty: int = Field(ge=0)

class ReviewCreate(BaseModel):
    user_id: int
    rating: int = Field(ge=1, le=5)
    review_text: str = Field(min_length=1)
    order_id: int | None = None
    master_id: int | None = None

class ReviewUpdate(BaseModel):
    rating: int | None = Field(default=None, ge=1, le=5)
    review_text: str | None = None