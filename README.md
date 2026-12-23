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
photos_way=
max_photo_mb=5
```

- `db_server` — обязательный параметр, имя SQL Server/LocalDB.
- `import_way` — необязательная папка с Excel-файлами для первичного импорта.
  Если параметр не задан, база создаётся пустой. Импорт выполняется только
  при создании новой базы данных из четырёх файлов:
  `Service_Users_import.xlsx`, `Service_Catalog_import.xlsx`,
  `Service_Orders_import.xlsx`, `Service_Reviews_import.xlsx`.
- `photos_way` — необязательная папка для файлов фото каталога,
  по умолчанию `server/uploads/catalog`.
- `max_photo_mb` — максимальный размер одного фото в мегабайтах, по умолчанию `5`.

## Авторизация

- `POST /api/auth/register` — регистрация клиента.
- `POST /api/auth/login` — вход, возвращает токен.
- `GET /api/auth/me` — текущий пользователь.
- `GET /api/auth/users` — список пользователей (только администратор).
- Изменение каталога, статусов, ролей и удаление заявок доступно только администратору.
- Работа с заявками и добавление позиций — мастеру или администратору.
- Пароли хранятся в виде bcrypt-хешей

## Фото каталога

Файлы хранятся в папке (`photos_way`), а в таблице `catalog_photo` — путь к файлу
и URL эндпоинта. Позиция каталога может иметь несколько фото (галерея).

- `GET /api/catalog/{item_id}/photos` — список фото позиции (по возрастанию `id`).
- При первичном импорте ссылки на фото из `Service_Catalog_import.xlsx` разбираются
  на имя файла, файлы копируются из `<import_way>/photos` в папку фото под
  уникальными именами и привязываются к позициям каталога.
- `GET /api/catalog/photo/{photo_id}` — файл фото.
- `POST /api/catalog/{item_id}/photos` — загрузка фото (только администратор),
  `multipart/form-data`: поле `file` (JPEG, PNG, WebP или AVIF).
- `DELETE /api/catalog/{item_id}/photos/{photo_id}` — удаление фото
  (только администратор).
- В выдаче каталога у позиции есть список `photos`; `photo_url` вычисляется
  как URL первого фото или пустая строка, если фото нет.
