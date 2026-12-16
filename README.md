# ChildProduct — «Детский»

Клиент-серверная система управления комплексным банковским продуктом «Детский»: C#, .NET 8, Windows Forms, ASP.NET Core Web API, Microsoft SQL Server Express, ADO.NET (`Microsoft.Data.SqlClient`). Клиент не подключается к БД: только HTTP/JSON к серверу. Исходный `Курсач ПСП.docx` оставлен без изменений; он относится к другой теме и не используется приложением.

## 1. Структура и полные пути

Все пути ниже указаны от корня репозитория `/home/user/kursov` (в Windows — корень клонированного репозитория). Полный исходный код каждого файла находится по этим путям; [полный индекс отдельных файлов](docs/file-index.md) содержит ссылки и абсолютные пути к каждому исходнику и конфигурации.

| Путь | Содержимое |
| --- | --- |
| `/home/user/kursov/ChildProduct.sln` | Решение: два основных проекта, общие контракты и тесты. |
| `/home/user/kursov/Directory.Build.props`, `/home/user/kursov/global.json`, `/home/user/kursov/.gitignore` | Общие настройки, .NET SDK и исключения Git. |
| `/home/user/kursov/src/ChildProduct.Shared/` | `ChildProduct.Shared.csproj`, `Constants.cs`, `Contracts.cs`, `Validation.cs`. |
| `/home/user/kursov/src/ChildProduct.Server/` | `ChildProduct.Server.csproj`, `Program.cs`, `appsettings.json`, `appsettings.Development.json`, `Properties/launchSettings.json`, `Controllers/`, `Data/`, `Security/`. |
| `/home/user/kursov/src/ChildProduct.Client/` | `ChildProduct.Client.csproj`, `Program.cs`, `ApiClient.cs`, `Ui.cs`, `appsettings.json`, `Forms/`. |
| `/home/user/kursov/database/01_CreateDatabase.sql` | Создание базы, таблиц, ключей, индексов и справочников. |
| `/home/user/kursov/database/02_SeedData.sql` | Демонстрационные пользователи, продукт, компоненты, инициативы, задачи, риски, KPI, документ и аудит. |
| `/home/user/kursov/database/03_Verify.sql` | Проверка схемы, данных и хешей. |
| `/home/user/kursov/tests/ChildProduct.Server.Tests/` | `ChildProduct.Server.Tests.csproj`, `Program.cs`: автономные тесты без SQL. |
| `/home/user/kursov/docs/architecture.md` | Архитектура, REST API, роли и этапы. |
| `/home/user/kursov/docs/database.md` | Описание таблиц, связей, ограничений и правил. |
| `/home/user/kursov/docs/user-guide.md` | Руководство пользователя. |
| `/home/user/kursov/docs/testing.md` | Проверка HTTP, ролей и бизнес-правил. |

## 2. Требования

- Windows 10/11 для запуска WinForms; сервер можно запускать на Windows или Linux.
- .NET 8 SDK (или более новый совместимый SDK; `global.json` разрешает переход на более новый SDK, проекты целятся в `net8.0`). Для клиента нужен Windows Desktop runtime .NET 8.
- SQL Server Express 2019/2022 или новее и SSMS. Для локального запуска по умолчанию используется `localhost\SQLEXPRESS` и Windows Authentication.
- Для первого `dotnet restore` нужен доступ к NuGet; на Windows при установке SDK пакеты обычно доступны через стандартный источник NuGet.

## 3. Этап 1 — база данных

1. Запустите SSMS и подключитесь к `localhost\SQLEXPRESS` (или своему экземпляру).
2. Откройте `database/01_CreateDatabase.sql`, выполните целиком (`F5`). Скрипт создаёт `ChildProductDB`, если её нет, и не удаляет данные.
3. Выполните `database/02_SeedData.sql` целиком. Повторный запуск не перезаписывает существующих пользователей/пароли и не дублирует данные.
4. Выполните `database/03_Verify.sql`: ожидается 12 таблиц, 4 роли, продукт «Детский», компоненты, инициативы, задачи, KPI, значения и `PasswordHashesWithWrongLength = 0`.

Для командной строки SSMS/SQL Server (необязательно, если скрипты уже выполнены через SSMS):

```powershell
sqlcmd -S "localhost\SQLEXPRESS" -E -b -i database/01_CreateDatabase.sql
sqlcmd -S "localhost\SQLEXPRESS" -E -b -i database/02_SeedData.sql
sqlcmd -S "localhost\SQLEXPRESS" -E -b -i database/03_Verify.sql
```

### Демонстрационные учётные записи

| Логин | Пароль (только для демонстрации) | Роль |
| --- | --- | --- |
| `admin` | `Admin123!` | Администратор |
| `head` | `Head123!` | Руководитель |
| `manager` | `Manager123!` | Менеджер продукта |
| `analyst` | `Analyst123!` | Аналитик |

В БД и SQL-скрипте хранятся только хеши и соли; открытые пароли выше — исключительно известные демо-доступы. Перед реальным использованием смените/деактивируйте демо-учётные записи и задайте постоянный ключ токенов. Саморегистрация создаёт неактивного аналитика, которого должен активировать администратор.

## 4. Этап 2 — сервер

Из корня репозитория (PowerShell):

```powershell
dotnet restore src/ChildProduct.Server/ChildProduct.Server.csproj
dotnet build src/ChildProduct.Server/ChildProduct.Server.csproj
dotnet run --project src/ChildProduct.Server/ChildProduct.Server.csproj
```

Проверка в отдельном терминале:

```powershell
curl.exe http://localhost:5080/api/health
```

Ожидается `{"status":"ok","application":"ChildProduct.Server"}`. Этот endpoint проверяет процесс, не БД. Для проверки БД войдите администратором и вызовите `GET /api/health/database` (см. `docs/testing.md`).

Настройки: `src/ChildProduct.Server/appsettings.json`. Строка подключения по умолчанию:

```text
Server=localhost\SQLEXPRESS;Database=ChildProductDB;Integrated Security=true;Encrypt=true;TrustServerCertificate=true;Connect Timeout=10;
```

Для другого экземпляра/SQL-учётной записи задайте переменную окружения `ConnectionStrings__ChildProductDB` (двойное подчёркивание). Для Production задайте `Auth__SigningKey` длиной не менее 32 байт; без него сервер не стартует в Production. В Development при пустом ключе генерируется случайный ключ на время процесса; после перезапуска требуется повторный вход. Не храните реальные секреты в Git.

```powershell
$env:ConnectionStrings__ChildProductDB = 'Server=localhost\SQLEXPRESS;Database=ChildProductDB;Integrated Security=true;Encrypt=true;TrustServerCertificate=true;'
$env:Auth__SigningKey = 'замените-на-случайную-строку-не-менее-32-байт'
```

Для удалённых клиентов сервер слушает `0.0.0.0:5080` в профиле запуска; откройте порт в брандмауэре. Вне локальной сети используйте HTTPS и доверенный сертификат; HTTP в профиле предназначен для разработки. `TrustServerCertificate=true` в примере допускает самоподписанный сертификат SQL Server; в Production настройте доверенный сертификат и `TrustServerCertificate=false`.

## 5. Этап 3 — клиент Windows Forms

В отдельном PowerShell на Windows:

```powershell
dotnet restore src/ChildProduct.Client/ChildProduct.Client.csproj
dotnet build src/ChildProduct.Client/ChildProduct.Client.csproj
dotnet run --project src/ChildProduct.Client/ChildProduct.Client.csproj
```

В форме входа можно изменить адрес API; по умолчанию он берётся из `src/ChildProduct.Client/appsettings.json`. Для клиента на другом компьютере укажите адрес сервера, например `http://192.168.1.10:5080/`; `localhost` означает компьютер самого клиента. Клиент не содержит строки подключения к SQL.

## 6. Проверка всего решения и тестов

```powershell
dotnet restore ChildProduct.sln
dotnet build ChildProduct.sln
dotnet run --project tests/ChildProduct.Server.Tests/ChildProduct.Server.Tests.csproj
```

Тестовый проект — исполняемый тестовый раннер без дополнительных NuGet-пакетов; он проверяет PBKDF2, подпись токена, валидацию, KPI, отчёт и CSV. Для интеграционной проверки SQL/ролей используйте `docs/testing.md`.

## 7. Роли и функциональность

- Администратор: пользователи, назначение ролей и изменение их отображаемых названий, справочники, журнал; исключительное удаление утверждённых инициатив.
- Руководитель: просмотр, согласование/отклонение инициатив, контроль статусов задач, отчёты и KPI.
- Менеджер продукта: паспорт, компоненты, инициативы, задачи, риски, документы; подача/отзыв инициатив.
- Аналитик: просмотр, KPI, план/факт, отчёты и CSV.

Полная матрица, REST API и бизнес-процессы: `docs/architecture.md`. Пользовательские сценарии: `docs/user-guide.md`.
