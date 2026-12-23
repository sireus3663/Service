import bcrypt
from sqlalchemy import *
from sqlalchemy.orm import *
from sqlalchemy.engine import *
from data_base.models import Base
from logger import log_error, log_info, log_warning
from pathlib import Path


class DBCore:
    #session - отдаёт сессию для работы с ней. Коммит явно надо прописать в конце

    def __init__(self):
        self.import_way = None
        try:
            self.host = self._read_config()
        except Exception as exc:
            log_error("DB", f"Ошибка чтения конфига базы данных: {exc}")
            raise
        connection_url = URL.create(
            "mssql+pyodbc",
            host=self.host,
            database="service", #всегда сервис будет
            query={
                "driver": "ODBC Driver 17 for SQL Server",
                "Trusted_Connection": "yes",
                "TrustServerCertificate": "yes",
            },
        )
        flag = self._ensure_database_exists(connection_url)
        self.engine = create_engine(connection_url)
        Base.metadata.create_all(self.engine)
        
        if self.import_way and flag:
            try:
                from data_base.import_excel import import_all
                log_info("DB", f"Запуск импорта из {self.import_way}")
                import_all(self, self.import_way)
            except Exception as exc:
                log_error("DB", f"Ошибка импорта данных: {exc}")
                raise
        else:
            log_warning("DB", "import_way не задан или бд уже созданно")

    def _read_config(self):
        config_path = Path(__file__).resolve().parent.parent / "config.txt" # были проблемы с обнаружением пути. Эта штука их решает
        server = None
        with open(config_path, "r", encoding="utf-8") as file:
            for line in file:
                line = line.strip()
                if line.startswith("db_server="):
                    server = line.split("=", 1)[1].strip()
                elif line.startswith("import_way="):
                    value = line.split("=", 1)[1].strip()
                    self.import_way = value or None
        if not server:
            raise ValueError("В файле конфигурации не найден параметр db_server")

        return server

    def _ensure_database_exists(self, url: URL):
        master_url = url.set(database="master")
        master_engine = create_engine(master_url, isolation_level="AUTOCOMMIT")
        flag = False #флаг на импорт из тестовых данных
        with master_engine.connect() as conn:
            exists = conn.execute(
                text("SELECT 1 FROM sys.databases WHERE name = :name"),
                {"name": url.database},
            ).scalar()

            if not exists:
                conn.execute(text(f"CREATE DATABASE [{url.database}]"))
                log_info("DB", "База данных создана с нуля")
                flag = True
        master_engine.dispose()
        return flag

    def create_admin(self):
        from data_base.CRUD_commands import UserCommands
        password_hash = bcrypt.hashpw(b"admin", bcrypt.gensalt()).decode()
        with self.session() as s:
            UserCommands(s).create_user(
                login="admin",
                email="admin@service.local",
                password_hash=password_hash,
                full_name="Администратор",
                phone="",
                role="admin",
            )
            s.commit()

    def session(self):
        return Session(bind=self.engine, autoflush=True)
    
        