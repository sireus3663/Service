import secrets
from data_base.core import DBCore
from data_base.CRUD_commands import UserCommands


class Tokenizer:
    def __init__(self, session, uc):
        self.db = session
        self.uc = uc
        
    def create_token(self, user_id):
        key = secrets.token_hex(64) # 128 значный ключ токена
        self.uc.add_token(user_id, key)
        self.db.flush()
        return key
        
        
    