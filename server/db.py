from fastapi import HTTPException
from data_base.core import DBCore
_db_core = None

def get_session():
    global _db_core
    if _db_core is None:
        try:
            _db_core = DBCore()
        except Exception:
            raise HTTPException(status_code=503, detail="Нет подключения к базе данных")
    return _db_core.session()