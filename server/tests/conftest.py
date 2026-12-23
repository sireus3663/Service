import sys
from pathlib import Path
import bcrypt
import pytest
from fastapi.testclient import TestClient
from sqlalchemy import create_engine, event
from sqlalchemy.orm import Session
from sqlalchemy.pool import StaticPool
SERVER_DIR = Path(__file__).resolve().parent.parent
if str(SERVER_DIR) not in sys.path:
    sys.path.insert(0, str(SERVER_DIR))
import db
from main import app
from data_base.models import Base
from data_base.CRUD_commands import UserCommands, CatalogCommands, OrderCommands
from routers.accounts.tokenizer import Tokenizer

class TestDBCore:
    def __init__(self):
        self.engine = create_engine(
            "sqlite://",
            connect_args={"check_same_thread": False},
            poolclass=StaticPool,
        )
        @event.listens_for(self.engine, "connect")
        def _set_fk(dbapi_conn, _conn_record):
            cursor = dbapi_conn.cursor()
            cursor.execute("PRAGMA foreign_keys=ON")
            cursor.close()
        Base.metadata.create_all(self.engine)

    def session(self):
        return Session(bind=self.engine, autoflush=True)

    def create_admin(self):
        password_hash = bcrypt.hashpw(b"admin", bcrypt.gensalt()).decode()
        with self.session() as s:
            uc = UserCommands(s)
            if uc.get_user_by_login("admin") is None:
                uc.create_user(
                    login="admin",
                    email="admin@service.local",
                    password_hash=password_hash,
                    full_name="Администратор",
                    phone="",
                    role="admin",
                )
                s.commit()

    def dispose(self):
        self.engine.dispose()

@pytest.fixture()
def test_db(monkeypatch):
    core = TestDBCore()
    monkeypatch.setattr(db, "_db_core", core)
    yield core
    core.dispose()

@pytest.fixture()
def client(test_db):
    return TestClient(app)

@pytest.fixture()
def users(test_db):
    data = {}
    with test_db.session() as s:
        uc = UserCommands(s)
        tok = Tokenizer(s, uc)
        for role in ("client", "master", "admin"):
            pwd_hash = bcrypt.hashpw(b"pass123", bcrypt.gensalt(rounds=4)).decode()
            u = uc.create_user(
                login=f"{role}_user",
                email=f"{role}@test.local",
                password_hash=pwd_hash,
                full_name=f"Тест {role}",
                phone="+79990000000",
                role=role,
            )
            key = tok.create_token(u.id)
            data[role] = {
                "id": u.id,
                "login": u.login,
                "token": key,
                "headers": {"Authorization": f"Bearer {key}"},
            }
        s.commit()
    return data

@pytest.fixture()
def base_data(test_db, users):
    with test_db.session() as s:
        uc = UserCommands(s)
        cc = CatalogCommands(s)
        oc = OrderCommands(s)
        dev = uc.create_device(users["client"]["id"], "Ноутбук", "Lenovo ThinkPad", "SN-001")
        cat = cc.create_category("Ремонт ноутбуков", "Услуги и запчасти для ноутбуков")
        service = cc.create_catalog_item(
            "Чистка ноутбука", "service", cat.id, "Замена термопасты", 1500, "1 день", "", 0, 0
        )
        part = cc.create_catalog_item(
            "Аккумулятор Lenovo", "part", cat.id, "Оригинальная батарея", 3500, "в наличии", "", 0, 5
        )
        st1 = oc.create_status("Новая заявка", 1)
        st2 = oc.create_status("В работе", 2)
        s.commit()
        return {
            "device_id": dev.id,
            "category_id": cat.id,
            "service_id": service.id,
            "part_id": part.id,
            "status_new_id": st1.id,
            "status_work_id": st2.id,
        }