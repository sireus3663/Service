# Сервисный центр — клиент

Клиент на C# .NET 8 (WinForms). Сервер на Python (FastAPI) и SQL Server находится в соседней папке `server and data base`.

## Запуск сервера

1. Проверить SQL Server:
```powershell
Get-Service 'MSSQL$SQLEXPRESS'
Start-Service 'MSSQL$SQLEXPRESS'
```

2. Проверить `server and data base\server\config.txt` (UTF-8 без BOM):
```ini
db_server=.\SQLEXPRESS
import_way=C:\Users\User\Desktop\Service Center\server and data base\imports
```

3. Установить зависимости и запустить сервер:
```powershell
cd "C:\Users\User\Desktop\Service Center\server and data base\server"
& "C:\Users\User\AppData\Local\Python\bin\python.exe" -m pip install -r requirements.txt
& "C:\Users\User\AppData\Local\Python\bin\python.exe" main.py
```

Сервер работает на `http://127.0.0.1:8000`. Проверка:
```powershell
Invoke-WebRequest -Uri "http://127.0.0.1:8000/api/health" -UseBasicParsing
```
Ожидается `{"status":"ok"}`.

## Запуск клиента

```powershell
cd "C:\Users\User\Desktop\Service Center\client"
dotnet build "Service center.sln"
dotnet run --project "Service center\Service center.csproj"
```

## Проверка работы

1. Войти с логином `admin` и паролем `admin`.
2. «Каталог»: должно быть 8 позиций, работают поиск и фильтр по типу.
3. «Профиль»: отображаются логин, имя, email, роль, токен.
4. «Устройства»: у `admin` список пустой; нажмите «Регистрация», создайте нового пользователя и добавьте ему устройство, например `Планшет` / `iPad Air` / `SN-TEST-001`.
5. «Мои заявки»: у нового пользователя список пустой.
6. Нажмите «Выйти» и войдите под созданным пользователем.

## Учётные записи

| Логин | Роль | Пароль |
|---|---|---|
| `admin` | администратор | `admin` |
| `admin_volkova` | администратор | не задан (импорт из Excel) |
| `client_ivanov`, `client_smirnova`, `client_orlov`, `client_lebedeva` | клиент | не задан (импорт из Excel) |
| `master_petrov`, `master_kuzmin`, `master_sokolov` | мастер | не задан (импорт из Excel) |

Войти можно только под `admin / admin`: у импортированных пользователей в Excel неполные хэши паролей. Новых пользователей создавайте кнопкой «Регистрация».
