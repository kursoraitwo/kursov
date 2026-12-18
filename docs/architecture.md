# Архитектура «Детский»

## Проекты

| Путь | Назначение |
| --- | --- |
| `src/ChildProduct.Client/ChildProduct.Client.csproj` | Windows Forms, .NET 8 Windows, HTTP-клиент; не имеет строки подключения и SQL-зависимостей. |
| `src/ChildProduct.Server/ChildProduct.Server.csproj` | ASP.NET Core Web API, .NET 8; авторизация, бизнес-правила, ADO.NET/Microsoft.Data.SqlClient. |
| `src/ChildProduct.Shared/ChildProduct.Shared.csproj` | Общие DTO, роли, статусы, валидация и расчёт KPI; без зависимостей от UI и SQL. |
| `tests/ChildProduct.Server.Tests/ChildProduct.Server.Tests.csproj` | Исполняемые автономные тесты безопасности и бизнес-расчётов. |
| `database/01_CreateDatabase.sql` | Идемпотентное создание ChildProductDB и справочников; не удаляет данные. |
| `database/02_SeedData.sql` | Идемпотентное наполнение; хеши PBKDF2, без открытых паролей. |
| `database/03_Verify.sql` | Проверка таблиц, количества данных и длины хешей. |
| `database/AddClientsModule.sql` | Клиенты, связи, подключения, специальные услуги, настройки и подарки; идемпотентное расширение. |

## Поток запросов

```text
Windows Forms → ApiClient (HTTP/JSON, Authorization: Bearer) → ASP.NET Core
  → аутентификация (HMAC + активная учётная запись в БД) → [Authorize] по роли
  → валидация DTO и бизнес-правил → SqlRepository (параметризованный ADO.NET)
  → SQL Server Express (ChildProductDB) → HTTP JSON / файл / ProblemDetails
```

- Сервер не доверяет роли или идентификатору из тела запроса; роль берётся из БД при каждом запросе, автор определяется из подписанного токена. Токен содержит только ID, срок действия и `SecurityStamp`, не пароль и не роль. Изменение роли применяется при следующем запросе; сброс/смена пароля инвалидирует старые токены.
- Саморегистрация создаёт **неактивного аналитика**; роль не принимается от клиента. Администратор активирует пользователя и может назначить любую из четырёх ролей. Создание пользователя администратором может сразу активировать учётную запись.
- Пароли: PBKDF2-HMAC-SHA256, индивидуальная 16-байтная соль, 32-байтный хеш, 210000 итераций, сравнение за постоянное время. В БД не хранится пароль в открытом виде.
- Мутации и аудит выполняются в одной SQL-транзакции. Для неудачного входа журналируется событие без пароля; ключ токена не выводится в журнал. `DELETE` пользователя деактивирует его и сохраняет историю; последнего активного администратора нельзя деактивировать или понизить. Выход меняет `SecurityStamp`: все ранее выданные токены этого пользователя становятся недействительными.
- Статусы бизнес-процессов фиксированы; администратор управляет четырьмя справочниками: тип компонента, приоритет, уровень риска, единица KPI. Используемые элементы справочников нельзя удалить; деактивация сохраняет исторические записи.
- Инициатива: `Draft → Pending → Approved/Rejected`; `Pending → Draft` (отзыв менеджером); `Rejected → Pending` (повторная подача после редактирования). Утверждённую инициативу может удалить только администратор; при удалении связанные задачи/риски/документы сохраняются с пустой связью. Решение принимает только руководитель.
- Период KPI — первый день месяца; уникален в пределах KPI. План/факт могут быть пустыми по отдельности, но не одновременно. Отчёты показывают процент достижения с учётом направления KPI и процент завершения задач.
- Продукт/компоненты/инициативы/задачи/риски доступны всем авторизованным для чтения; создание/редактирование ограничено ролью. Это позволяет администратору перейти к исключительному удалению утверждённых инициатив. Отчёты доступны руководителю, аналитику и менеджеру продукта.

## REST API

| Метод | URL | Доступ |
| --- | --- | --- |
| GET | `/api/health` | без авторизации, проверка процесса; БД проверяется отдельно `/api/health/database` |
| POST | `/api/auth/login`, `/api/auth/register` | без авторизации |
| GET | `/api/auth/me` | авторизованный |
| POST | `/api/auth/change-password`, `/api/auth/logout` | авторизованный |
| GET/POST | `/api/users` | администратор |
| GET/PUT/DELETE | `/api/users/{id}` | администратор; DELETE — деактивация |
| GET | `/api/roles` | администратор; `/api/users/assignees` — менеджер и руководитель |
| GET/PUT | `/api/roles/{id}` | администратор; разрешено менять только отображаемое название, системные коды четырёх ролей фиксированы |
| GET/POST | `/api/products`, `/api/components`, `/api/initiatives`, `/api/tasks`, `/api/risks` | чтение всем; запись менеджеру продукта (для инициатив — также удаление администратором) |
| GET/PUT/DELETE | соответствующий `/{id}` | чтение всем; запись менеджеру; удаление утверждённых инициатив — администратор |
| POST | `/api/initiatives/{id}/submit`, `/withdraw` | менеджер продукта |
| POST | `/api/initiatives/{id}/decision` | руководитель |
| PATCH | `/api/tasks/{id}/status` | менеджер продукта или руководитель |
| GET/POST | `/api/kpi` | чтение всем; запись аналитику |
| GET/PUT/DELETE | `/api/kpi/{id}` | чтение всем; запись аналитику |
| GET/POST | `/api/kpi/{id}/values` | чтение всем; запись аналитику |
| PUT/DELETE | `/api/kpi/{id}/values/{valueId}` | аналитик |
| GET | `/api/reports/summary?productId=&from=&to=`, `/api/reports/export?...` | руководитель, аналитик, менеджер продукта |
| GET | `/api/dictionaries?category=` | всем авторизованным |
| POST/PUT/DELETE | `/api/dictionaries`, `/api/dictionaries/{id}` | администратор |
| GET | `/api/documents?productId=`, `/api/documents/{id}/download` | всем авторизованным |
| POST/DELETE | `/api/documents`, `/api/documents/{id}` | менеджер продукта |
| GET | `/api/audit?search=&from=&to=&action=` | администратор |

Все коллекции поддерживают `search`; доменные коллекции также `productId`, где применимо, и `status` для инициатив, задач, рисков и продуктов. Параметры фильтров не обязательны. Ошибки: 400 (валидация), 401 (авторизация), 403 (роль), 404, 409 (уникальность/бизнес-конфликт), 503 (БД недоступна или конфликт правил сравнения SQL 468), 500 (неожиданная ошибка). Формат ошибок — `application/problem+json` (`detail`, `errors`, `code` для диагностируемых ошибок SQL).

## Модуль клиентов

Клиенты — записи, не учётные записи сотрудников. `ClientsController`, `ClientRelationshipsController`, `ClientProductsController`, `GiftsController` используют существующий `ApiController`, JWT, роли и транзакционный `SqlRepository`. Специализированные данные находятся в `DepositDetails`, `CardDetails`, `InsuranceDetails`, `GiftIssuances`; настройки — в `ComponentServiceSettings` и `GiftCatalog`. История мутаций хранится в существующем `AuditLogs`. Полная матрица, API, SQL и список файлов: [clients-module.md](clients-module.md).

## Этапы разработки и проверки

1. Структура решения, `01_CreateDatabase.sql` и `02_SeedData.sql`: выполнить через SSMS, затем `03_Verify.sql`.
2. Сервер: `dotnet build src/ChildProduct.Server/ChildProduct.Server.csproj`, `dotnet run --project src/ChildProduct.Server/ChildProduct.Server.csproj`, затем `curl http://localhost:5080/api/health`.
3. Клиент: на Windows `dotnet build src/ChildProduct.Client/ChildProduct.Client.csproj`, `dotnet run --project src/ChildProduct.Client/ChildProduct.Client.csproj` (в отдельном терминале от сервера).
4. Проверка: `dotnet run --project tests/ChildProduct.Server.Tests/ChildProduct.Server.Tests.csproj`; сценарии HTTP описаны в `docs/testing.md`.
