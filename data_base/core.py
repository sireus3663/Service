from sqlalchemy import *
from sqlalchemy.orm import *
from sqlalchemy.engine import *
from data_base.models import Base
    
class DBCore:
    #session - отдаёт сессию для работы с ней. Коммит явно надо прописать в конце
    
    def __init__(self):
        connection_url = URL.create(
        "mssql+pyodbc",
        host=self._read_config(),
        database="service", #всегда сервис будет
        query={
            "driver": "ODBC Driver 17 for SQL Server",
            "Trusted_Connection": "yes",
            "TrustServerCertificate": "yes",
            },
        )
        self._ensure_database_exists(connection_url)
        self.engine = create_engine(connection_url)
        Base.metadata.create_all(self.engine)
    
    def _read_config(self):
        with open("config.txt", "r", encoding="utf-8") as file:
            for line in file:
                line = line.strip() 
                if line.startswith("db_server="):
                    server = line.split("=", 1)[1].strip()
                    return server
            raise ValueError("В файле конфигурации не найден параметр db_server")

    def _ensure_database_exists(self, url: URL):
        master_url = url.set(database="master")
        master_engine = create_engine(master_url, isolation_level="AUTOCOMMIT")

        with master_engine.connect() as conn:
            exists = conn.execute(
                text("SELECT 1 FROM sys.databases WHERE name = :name"),
                {"name": url.database},
            ).scalar()

            if not exists:
                conn.execute(text(f"CREATE DATABASE [{url.database}]"))
                print("базы данных нет. Создаю новую") #LOG

        master_engine.dispose()

    def session(self):
        return Session(bind=self.engine, autoflush=True)
    
        