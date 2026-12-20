# Серверная часть - "Сервисный центр"

REST API сервер на Python + FastAPI поверх модуля БД `data_base/` (SQLAlchemy + MS SQL Server).

## Структура
- `main.py` - запуск FastAPI, CORS, логирование запросов, глобальный обработчик ошибок, `/api/health`.
- `db.py` - подключение к `DBCore` из `data_base/core.py`.
- `auth_helper.py` - проверка заголовка `Authorization: Bearer <token>` и прав 4 ролей (`guest`, `client`, `master`, `admin`).
- `logger.py` - запись событий и ошибок в консоль и `logs/server.log`.
- `data_base/` - модели таблиц, подключение к MS SQL и CRUD-команды.
- `routers/auth.py`, `routers/acc_sys/` - авторизация, токены, устройства, роли мастеров и специализации.
- `catalog_system/` - категории, каталог услуг/запчастей (поиск, фильтры, сортировка, CRUD, остатки) и отзывы.
- `order_system/` - заявки на ремонт, трекинг по номеру, статусы с историей, услуги и списание запчастей со склада.
- `import_excel.py` - автоматический импорт 4 исходных файлов из папки `import/`.

## Установка и запуск

```powershell
pip install -r requirements.txt
python import_excel.py
python main.py
```

Если нужно на защите входить под импортированными аккаунтами (`admin_volkova`, `master_petrov`, `client_ivanov`), запусти импорт с флагом (он заменит 29-символьные заглушки из Excel на рабочий `bcrypt`-пароль `123456`):
```powershell
python import_excel.py --demo-passwords
```

После запуска:
- Проверка работы: `http://127.0.0.1:8000/api/health`
- Интерактивная документация Swagger: `http://127.0.0.1:8000/docs`
- Журнал событий сервера: `logs/server.log`
