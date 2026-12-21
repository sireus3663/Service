from datetime import datetime
from decimal import Decimal
from typing import Optional

from sqlalchemy import *
from sqlalchemy.orm import *

#пояснение кода: тут использованн более современный стиль написания таблиц

class Base(DeclarativeBase):
    pass

class Token(Base):
    __tablename__ = "token"
    id: Mapped[int] = mapped_column(primary_key=True)
    user_id: Mapped[int] = mapped_column(ForeignKey("user.id"))
    created_at: Mapped[datetime] = mapped_column(DateTime, default=datetime.now)
    key: Mapped[str] = mapped_column(Unicode(128))
    
    
    
class User(Base):
    __tablename__ = "user"

    id: Mapped[int] = mapped_column(primary_key=True)
    login: Mapped[str] = mapped_column(Unicode(50), unique=True)
    email: Mapped[str] = mapped_column(Unicode(100), unique=True)
    password_hash: Mapped[str] = mapped_column(Unicode(100))
    full_name: Mapped[str] = mapped_column(Unicode(150))
    phone: Mapped[str] = mapped_column(Unicode(20))
    role: Mapped[str] = mapped_column(Unicode(30), default="client")
    created_at: Mapped[datetime] = mapped_column(DateTime, default=datetime.now)

    devices: Mapped[list["Device"]] = relationship(back_populates="user")
    orders_as_client: Mapped[list["Order"]] = relationship(
        back_populates="client", foreign_keys="Order.user_id"
    )
    orders_as_master: Mapped[list["Order"]] = relationship(
        back_populates="master", foreign_keys="Order.master_id"
    )
    specializations: Mapped[list["MasterSpecialization"]] = relationship(
        back_populates="user"
    )


class Device(Base):
    __tablename__ = "device"

    id: Mapped[int] = mapped_column(primary_key=True)
    user_id: Mapped[int] = mapped_column(ForeignKey("user.id"))
    device_type: Mapped[str] = mapped_column(Unicode(50))
    model: Mapped[str] = mapped_column(Unicode(100))
    serial_number: Mapped[str] = mapped_column(Unicode(50))
    created_at: Mapped[datetime] = mapped_column(DateTime, default=datetime.now)

    user: Mapped["User"] = relationship(back_populates="devices")
    orders: Mapped[list["Order"]] = relationship(back_populates="device")


class Specialization(Base):
    __tablename__ = "specialization"

    id: Mapped[int] = mapped_column(primary_key=True)
    name: Mapped[str] = mapped_column(Unicode(100))

    masters: Mapped[list["MasterSpecialization"]] = relationship(
        back_populates="specialization"
    )


class MasterSpecialization(Base):
    __tablename__ = "master_specialization"

    user_id: Mapped[int] = mapped_column(ForeignKey("user.id"), primary_key=True)
    specialization_id: Mapped[int] = mapped_column(
        ForeignKey("specialization.id"), primary_key=True
    )

    user: Mapped["User"] = relationship(back_populates="specializations")
    specialization: Mapped["Specialization"] = relationship(back_populates="masters")


class Status(Base):
    __tablename__ = "status"

    id: Mapped[int] = mapped_column(primary_key=True)
    name: Mapped[str] = mapped_column(Unicode(50))
    sort_order: Mapped[int] = mapped_column(Integer, default=0)


class Order(Base):
    __tablename__ = "order"

    id: Mapped[int] = mapped_column(primary_key=True)
    order_number: Mapped[str] = mapped_column(Unicode(20), unique=True)
    user_id: Mapped[int] = mapped_column(ForeignKey("user.id"))
    device_id: Mapped[int] = mapped_column(ForeignKey("device.id"))
    master_id: Mapped[Optional[int]] = mapped_column(ForeignKey("user.id"))
    status_id: Mapped[int] = mapped_column(ForeignKey("status.id"))
    malfunction: Mapped[str] = mapped_column(UnicodeText)
    created_at: Mapped[datetime] = mapped_column(DateTime, default=datetime.now)

    client: Mapped["User"] = relationship(
        back_populates="orders_as_client", foreign_keys=[user_id]
    )
    master: Mapped[Optional["User"]] = relationship(
        back_populates="orders_as_master", foreign_keys=[master_id]
    )
    device: Mapped["Device"] = relationship(back_populates="orders")
    status: Mapped["Status"] = relationship()
    items: Mapped[list["OrderItem"]] = relationship(back_populates="order")
    status_history: Mapped[list["OrderStatusHistory"]] = relationship(
        back_populates="order"
    )
    reviews: Mapped[list["Review"]] = relationship(back_populates="order")


class OrderStatusHistory(Base):
    __tablename__ = "order_status_history"

    id: Mapped[int] = mapped_column(primary_key=True)
    order_id: Mapped[int] = mapped_column(ForeignKey("order.id"))
    status_id: Mapped[int] = mapped_column(ForeignKey("status.id"))
    changed_at: Mapped[datetime] = mapped_column(DateTime, default=datetime.now)

    order: Mapped["Order"] = relationship(back_populates="status_history")
    status: Mapped["Status"] = relationship()


class OrderItem(Base):
    __tablename__ = "order_item"

    id: Mapped[int] = mapped_column(primary_key=True)
    order_id: Mapped[int] = mapped_column(ForeignKey("order.id"))
    catalog_item_id: Mapped[int] = mapped_column(ForeignKey("catalog_item.id"))
    quantity: Mapped[int] = mapped_column(Integer, default=1)
    price_at_order: Mapped[Decimal] = mapped_column(Numeric(10, 2))

    order: Mapped["Order"] = relationship(back_populates="items")
    catalog_item: Mapped["CatalogItem"] = relationship(back_populates="order_items")


class Category(Base):
    __tablename__ = "category"

    id: Mapped[int] = mapped_column(primary_key=True)
    name: Mapped[str] = mapped_column(Unicode(100))
    description: Mapped[str] = mapped_column(Unicode(255))

    items: Mapped[list["CatalogItem"]] = relationship(back_populates="category")


class CatalogItem(Base):
    __tablename__ = "catalog_item"

    id: Mapped[int] = mapped_column(primary_key=True)
    average_rating: Mapped[float] = mapped_column(Float)
    item_type: Mapped[str] = mapped_column(Unicode(20))
    name: Mapped[str] = mapped_column(Unicode(150))
    category_id: Mapped[int] = mapped_column(ForeignKey("category.id"))
    description: Mapped[str] = mapped_column(UnicodeText)
    price: Mapped[Decimal] = mapped_column(Numeric(10, 2))
    lead_time: Mapped[str] = mapped_column(Unicode(50))
    stock_qty: Mapped[int] = mapped_column(Integer, default=0)

    category: Mapped["Category"] = relationship(back_populates="items")
    order_items: Mapped[list["OrderItem"]] = relationship(back_populates="catalog_item")
    reviews: Mapped[list["Review"]] = relationship(back_populates="item")
    photos: Mapped[list["CatalogPhoto"]] = relationship(back_populates="item")


class CatalogPhoto(Base):
    __tablename__ = "catalog_photo"

    id: Mapped[int] = mapped_column(primary_key=True)
    catalog_item_id: Mapped[int] = mapped_column(ForeignKey("catalog_item.id"))
    file_path: Mapped[str] = mapped_column(Unicode(255))
    endpoint_path: Mapped[str] = mapped_column(Unicode(255))

    item: Mapped["CatalogItem"] = relationship(back_populates="photos")


class Review(Base):
    __tablename__ = "review"

    id: Mapped[int] = mapped_column(primary_key=True)
    order_id: Mapped[Optional[int]] = mapped_column(ForeignKey("order.id"))
    user_id: Mapped[int] = mapped_column(ForeignKey("user.id"))
    catalog_item_id: Mapped[int] = mapped_column(ForeignKey("catalog_item.id"))
    master_id: Mapped[Optional[int]] = mapped_column(ForeignKey("user.id"))
    rating: Mapped[int] = mapped_column(Integer)
    review_text: Mapped[str] = mapped_column(UnicodeText)
    created_at: Mapped[datetime] = mapped_column(DateTime, default=datetime.now)

    order: Mapped[Optional["Order"]] = relationship(back_populates="reviews")
    client: Mapped["User"] = relationship(foreign_keys=[user_id])
    master: Mapped[Optional["User"]] = relationship(foreign_keys=[master_id])
    item: Mapped["CatalogItem"] = relationship(back_populates="reviews")
    
    
