# Модуль «Клиенты» и комплексный продукт «Детский»

Это расширение существующей системы, а не отдельное приложение. Сохранены исходные четыре роли сотрудников (`Admin`, `Head`, `ProductManager`, `Analyst`), вход только для сотрудников, прежние таблицы/данные и функции продукта, компонентов, инициатив, задач, рисков, KPI, документов и журнала. Дети и родители — записи `Clients`, не пользователи: им не создаются логины, пароли, роли и отдельная аутентификация. Все данные учебные/вымышленные. Нет реальных счетов, номеров карточек, CVV/PIN, платёжных реквизитов, переводов, платежей, страховых выплат и подключения к Беларусбанку.

## 1. Применение SQL (SSMS)

1. На существующей базе **не удаляйте и не очищайте** `ChildProductDB`. При необходимости сделайте резервную копию обычным способом SQL Server.
2. Если база ещё не развёрнута, выполните существующие `database/01_CreateDatabase.sql`, затем `database/02_SeedData.sql`. Если база уже существует, повторять эти скрипты не требуется.
3. Откройте и выполните целиком **`database/AddClientsModule.sql`** в SSMS (`F5`). Скрипт переключается на `ChildProductDB`, создаёт только отсутствующие таблицы/индексы/триггеры и добавляет отсутствующие компоненты/настройки/каталог. Повторное выполнение не перезаписывает существующие настройки и не дублирует компоненты. В конце показаны девять таблиц и семь компонентов.
4. Выполните `database/03_Verify.sql`: он проверяет все 21 таблицу, 26 дополнительных индексов, минимумы данных, фикстуры и целостность связей. `/api/health/database` под администратором также проверяет наличие 21 таблицы. API должен быть перезапущен после обновления кода.
5. Вымышленные клиенты включены по умолчанию (`@SeedDemoClients bit=1`): 8 клиентов (4 ребёнка, 4 родителя), 6 связей, 13 подключений, 3 вклада, 3 карточки, 2 страхования, 4 подарочных назначения/выдачи и история в `AuditLogs`. Телефоны пусты. Для схемы без фикстур можно установить `0`; повторный запуск с `1` не дублирует записи и не перезаписывает существующие. Список примеров: [отдельное руководство](user-manual.md).

PowerShell (необязательно, если выполнено в SSMS):

```powershell
sqlcmd -S "localhost\SQLEXPRESS" -E -b -i database/AddClientsModule.sql
```

## 2. Таблицы и связи

| Таблица | Назначение |
| --- | --- |
| `Clients` | `ClientId IDENTITY`, фамилия, имя, дата рождения, тип `Child/Parent` (в UI «Ребёнок»/«Родитель»), необязательный телефон, статус `Active/Inactive`, даты. Физического удаления нет. |
| `ClientRelationships` | `RelationshipId IDENTITY`, `ChildClientId` и `ParentClientId` FK → `Clients`, тип связи `Mother/Father/Guardian/OtherRepresentative`, признак законного представителя. Уникальная пара; самосвязь запрещена; SQL-триггер и API проверяют типы. Многие ко многим. |
| `ClientProducts` | `ClientProductId IDENTITY`, `ClientId` FK → `Clients`, `ComponentId` FK → существующий `Components.Id`, начало/окончание, общий статус `Active/Suspended/Completed`, специализированный статус, сотрудник и даты. История изменений хранится в `AuditLogs`. |
| `DepositDetails` | `ClientProductId` уникальный FK, название, валюта BYN/RUB, сумма, ставка, срок, пополнение, капитализация, представитель/ребёнок, сотрудник открытия. |
| `CardDetails` | `ClientProductId` уникальный FK, тип (представитель/дополнительная детская/основная детская), платёжная система, держатель, связанный ребёнок/представитель, срок действия и месяцев. Номеров карт и реквизитов нет. |
| `InsuranceDetails` | `ClientProductId` уникальный FK, программа, законный представитель, сумма защиты и стоимость, начало/окончание. |
| `ComponentServiceSettings` | `ComponentId` PK/FK → `Components.Id`; категория, уникальный код, условия и JSON-настройки (валюта, сроки, суммы, ставки, капитализация, возраст, варианты страхования). Название и доступность остаются в `Components`. |
| `GiftCatalog` | `GiftId IDENTITY`, название, возрастная категория, минимальный/максимальный возраст, доступность. |
| `GiftIssuances` | `GiftIssuanceId IDENTITY`, ребёнок, подключение, подарок, снимок названия/категории, дата выдачи, сотрудник, статус `Available/Assigned/Issued`. История сохраняется при изменении каталога. |

Проверки: обязательные поля; дата рождения не в будущем и не раньше 1900; дата окончания не раньше начала; существование клиента/компонента/связи; типы связи; активность для новых подключений; категории и статусы; суммы/ставки/сроки; возрастные предупреждения по настройкам. Для подарков возраст строго соответствует выбранному диапазону каталога. SQL CHECK и триггеры дополнительно защищают самосвязь, типы, будущие даты и возрастную категорию. Клиенты деактивируются, а не удаляются. Компонент с подключениями нельзя удалить физически: используйте статус `Archived` («Отключить»); история сохраняется.

## 3. Компоненты и настройки

Скрипт добавляет семь компонентов в продукт `Детский`, не меняя четыре исходных демо-компонента:

| Компонент | Код настройки | Начальные учебные значения |
| --- | --- | --- |
| Накопительный вклад «Растём вместе» | `DepositGrow` | BYN, 60 месяцев, минимальная сумма 0, ставка 0, пополнение разрешено, ежемесячная капитализация. |
| Накопительный вклад «На будущее» | `DepositFuture` | RUB, 60 месяцев, минимальная сумма 0, ставка 0, пополнение разрешено, ежемесячная капитализация. |
| Платёжная карточка законного представителя | `CardRepresentative` | возраст ребёнка 0–17 как предупреждение, срок 60 месяцев. |
| Дополнительная детская платёжная карточка | `CardChildAdditional` | возраст 6–18 как предупреждение, срок 35 месяцев. |
| Основная детская платёжная карточка | `CardChildMain` | возраст 14–18 как предупреждение, срок 60 месяцев. |
| Страхование «С заботой о детях» | `InsuranceChild` | 12 месяцев; варианты защиты 3000/5000 BYN, стоимость 0 как учебный заполнитель; возраст 0–17 как предупреждение. |
| Программа подарков для юных клиентов | `GiftProgram` | отдельный каталог подарков; подключение создаётся при назначении/выдаче. |

Каталог по умолчанию содержит вымышленные названия: «Копилка», «Ростомер», «Портативное зарядное устройство», «Учебный набор» с возрастными диапазонами. Менеджер может изменить/отключить подарки и компоненты, условия, валюту, сроки, суммы, ставки, капитализацию, возраст и варианты страхования. Значения `0` для ставок/стоимости — учебные заполнители, не действующие банковские условия. Для вариантов страхования в UI используется формат `3000:40.8;5000:67` (сумма защиты:стоимость).

Официальный источник для аналогии: [Беларусбанк — комплексный продукт «Детский»](https://belarusbank.by/fizicheskim_licam/kompleksnyy_produkt_detskiy/). Официальная страница описывает вклады «Растём вместе» (BYN) и «На будущее» (RUB), карточки, добровольное страхование «С заботой о детях» и подарки. Приведённые там условия могут меняться и не вшиты в код; приложение не является официальным программным обеспечением банка.

## 4. Права и UI

| Роль | Клиенты и услуги |
| --- | --- |
| `Admin` | Просмотр клиентов и карточки/связей; не видит подключённые услуги и отчёты клиентов. Старые административные функции сохранены. |
| `Head` | Просмотр клиентов, связей, услуг, настроек и отчётов; не изменяет данные модуля. |
| `ProductManager` | Создание/изменение/деактивация клиентов; создание/удаление связей; подключение/редактирование/статусы услуг; настройки компонентов; каталог/назначение/выдача подарков; отчёты. |
| `Analyst` | Просмотр клиентов, связей, услуг и настроек; анализ и отчёты; без изменений. |

В левом меню добавлен пункт **«Клиенты»**. В нём: поиск по фамилии/имени, фильтры типа/статуса, добавление/изменение, карточка, представители/связи, деактивация, кнопки «Все услуги», «Вклады», «Карточки», «Страхование», «Подарки». В карточке ребёнка есть отдельная область **«Комплексный продукт «Детский»»**: список подключений, подробности, история, статус и действия менеджера. В карточке родителя видны связанные дети и услуги, где он указан представителем. В `Компоненты` доступны «Подключённые клиенты», «Настройки/условия услуги», «Отключить». В `Отчёты по клиентам` доступны сводка, дети с услугами, вклады по виду/валюте, карточки, активное страхование, получившие подарки, использование компонентов и CSV.

## 5. REST API

Все маршруты требуют авторизации сотрудника; мутации дополнительно ограничены сервером ролью `ProductManager`.

| Метод и маршрут | Назначение |
| --- | --- |
| `GET /api/clients?search=&type=&status=` | Список/поиск/фильтры; все четыре роли. |
| `GET /api/clients/{id}` | Карточка клиента; все четыре роли. |
| `POST /api/clients`, `PUT /api/clients/{id}`, `PATCH /api/clients/{id}/status` | Создание, изменение, деактивация/активация; менеджер. |
| `GET /api/clients/{id}/relationships`, `GET /api/clientrelationships?clientId=` | Связи с любой стороны; все четыре роли. |
| `POST /api/clientrelationships`, `DELETE /api/clientrelationships/{id}` | Создание/удаление связи; менеджер. Удаление блокируется, если связь используется активной/приостановленной услугой. |
| `GET /api/clients/{id}/products` | Подключения клиента, включая услуги, где он связан как ребёнок/представитель; Head/ProductManager/Analyst. |
| `GET /api/clientproducts?clientId=&componentId=&status=&category=&search=` | Список услуг; Head/ProductManager/Analyst. |
| `GET /api/clientproducts/{id}`, `GET /api/clientproducts/{id}/history` | Детали и история; Head/ProductManager/Analyst. |
| `POST /api/clientproducts`, `PUT /api/clientproducts/{id}`, `PATCH /api/clientproducts/{id}/status` | Подключение/изменение/статус; менеджер. Подарки изменяются через отдельный API. |
| `GET /api/components/{id}/clients` | Все прямые и связанные клиенты компонента; Head/ProductManager/Analyst. |
| `GET /api/components/service-settings?productId=`, `GET /api/components/{id}/service-settings` | Настройки; Head/ProductManager/Analyst. |
| `PUT /api/components/{id}/service-settings` | Настройки; менеджер. |
| `GET /api/gifts/catalog?active=`, `GET /api/gifts/catalog/{id}` | Каталог; Head/ProductManager/Analyst. |
| `POST /api/gifts/catalog`, `PUT /api/gifts/catalog/{id}` | Каталог; менеджер. |
| `GET /api/gifts/issuances?clientId=&status=`, `GET /api/gifts/issuances/{id}` | Назначения/выдачи; Head/ProductManager/Analyst. |
| `POST /api/gifts/issuances`, `PATCH /api/gifts/issuances/{id}/status` | Назначение/выдача/статус; менеджер. |
| `GET /api/reports/clients`, `GET /api/reports/clients/export` | Отчёт и CSV; Head/ProductManager/Analyst. |

Статусы клиента: `Active/Inactive`. Общий статус подключения: `Active/Suspended/Completed`. Вклад: `Prepared/Open/Active/Closed/Suspended`; карточка: `Prepared/Active/Blocked/Expired/Closed`; страхование: `Prepared/Active/Completed/Canceled`; подарок: `Available/Assigned/Issued`. Русские подписи переводятся в UI; API принимает известные русские алиасы и нормализует в системные коды. Для специализированных услуг общий статус вычисляется из статуса услуги, если он задан; при изменении только общего статуса сервер синхронизирует известные соответствия. Для подарков статус меняется только через `/api/gifts/issuances`.

## 6. Проверка

```powershell
dotnet restore ChildProduct.sln
dotnet build ChildProduct.sln
dotnet run --project tests/ChildProduct.Server.Tests/ChildProduct.Server.Tests.csproj
```

Автономные тесты не требуют SQL. Для проверки реальной БД и четырёх ролей запустите API и выполните:

```powershell
dotnet run --project tests/ChildProduct.Server.Tests/ChildProduct.Server.Tests.csproj -- --integration --expect-demo-data
```

Необязательный полный сценарий модуля (`--clients`) создаёт только вымышленные записи с префиксом `Тест-`, два вклада, карточки, страхование, подарок, связи и аудит; затем завершает услуги, удаляет только созданную тестовую связь и деактивирует тестовых клиентов, не удаляя их историю:

```powershell
dotnet run --project tests/ChildProduct.Server.Tests/ChildProduct.Server.Tests.csproj -- --integration --expect-demo-data --clients
```

Проверка SQL-скриптов без SQL Server (не заменяет выполнение в SSMS): `sqlfluff parse --dialect tsql database` (для больших файлов в локальной конфигурации SQLFluff `large_file_skip_byte_limit = 0`). В этой среде SQL Server/SSMS и Windows Forms GUI недоступны; автономные тесты и статический разбор не подтверждают выполнение SQL или работу GUI.

## 7. Список файлов изменений

- `database/AddClientsModule.sql` — отдельный идемпотентный SQL-скрипт.
- `src/ChildProduct.Shared/ClientCodes.cs`, `ClientModels.cs`, `ClientValidation.cs` — коды, DTO и валидация; `Constants.cs`, `AuditLabels.cs` — роли доступа и русские события аудита.
- `src/ChildProduct.Server/Controllers/ClientsController.cs`, `ClientRelationshipsController.cs`, `ClientProductsController.cs`, `GiftsController.cs` — API; `ComponentsController.cs`, `ReportsController.cs`, `HealthController.cs` — интеграция.
- `src/ChildProduct.Server/Data/ClientRepository.cs`, `ClientProductRepository.cs`, `ClientGiftRepository.cs`, `ClientReportRepository.cs`, `ComponentServiceRepository.cs` — параметризованный ADO.NET и аудит; `CatalogRepository.cs`, `DatabaseSchema.cs`, `SqlParameters.cs`, `SqlRepository.cs` — защита истории, типы и схема; `Security/ErrorMiddleware.cs`, `SqlDiagnostics.cs` — диагностика.
- `src/ChildProduct.Client/Forms/ClientsForm.cs`, `ClientCardForm.cs`, `ClientProductsForm.cs`, `ClientProductEditor.cs`, `ClientUi.cs`, `GiftsForm.cs`, `ComponentServiceForm.cs`, `ClientReportsForm.cs` — формы; `MainForm.cs`, `ComponentsForm.cs` — навигация и интеграция.
- `tests/ChildProduct.Server.Tests/ClientModuleChecks.cs`, `ClientIntegrationChecks.cs` — проверки; `Program.cs`, `DatabaseChecks.cs`, `SqlScriptChecks.cs`, `IntegrationChecks.cs` — включение в существующий раннер.
- `README.md`, `docs/clients-module.md`, `docs/architecture.md`, `docs/database.md`, `docs/user-guide.md`, `docs/testing.md`, `docs/file-index.md` — документация.
