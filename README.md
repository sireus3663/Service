# Service Center API

## Запуск сервера

```powershell
python -m pip install -r requirements.txt
python main.py
```

Сервер сам подбирает свободный порт начиная с `8000` и пишет лог в `logs/server.log`.

## Конфигурация

Файл `config.txt` в корне `server/`:

```ini
db_server=(localdb)\MSSQLLocalDB
import_way=C:\path\to\excel\files
```

- `db_server` — обязательный параметр, имя SQL Server/LocalDB.
- `import_way` — необязательная папка с Excel-файлами для первичного импорта.
  Если параметр не задан, база создаётся пустой. Импорт выполняется только
  при создании новой базы данных из четырёх файлов:
  `Service_Users_import.xlsx`, `Service_Catalog_import.xlsx`,
  `Service_Orders_import.xlsx`, `Service_Reviews_import.xlsx`.

## Авторизация

- `POST /api/auth/register` — регистрация клиента.
- `POST /api/auth/login` — вход, возвращает токен.
- `GET /api/auth/me` — текущий пользователь.
- `GET /api/auth/users` — список пользователей (только администратор).
- Изменение каталога, статусов, ролей и удаление заявок доступно только администратору.
- Работа с заявками и добавление позиций — мастеру или администратору.
- Пароли хранятся в виде bcrypt-хешей
