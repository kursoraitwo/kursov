# База данных ChildProductDB

СУБД: Microsoft SQL Server Express 2019/2022 или новее. Скрипты выполняются в SSMS целиком: `database/01_CreateDatabase.sql` → `database/02_SeedData.sql` → `database/AddClientsModule.sql` → `database/03_Verify.sql`. Все скрипты не удаляют существующие данные; повторный запуск безопасен. Схема `dbo`. Проверочный скрипт отдельно показывает отсутствующие таблицы, 26 дополнительных индексов (16 базовых + 10 модуля), отсутствующие обязательные справочники, пустые таблицы, минимумы тестовых данных, фикстуры и нарушения целостности; результаты `MissingTable`, `MissingIndex`, `MissingDictionaryCode`, `EmptyTable`, `MissingDemoData` и `DataIntegrityIssues` должны быть пусты. Индексы создаются динамически только при отсутствии, чтобы повторное выполнение не вызывало ошибок редактора. В `DictionaryItems` ожидается 13 значений, включая `ComponentType/Service` и `ComponentType/Digital`.

## Таблицы и связи

| Таблица | Назначение и ключи |
| --- | --- |
| `Roles` | `Id` PK (1 Admin, 2 Head, 3 ProductManager, 4 Analyst), `Code` уникален и фиксирован, `Name` — изменяемое отображаемое название. |
| `Users` | `Id` PK, `Login` уникален без учёта регистра, `RoleId` FK → `Roles`, `FullName`, `IsActive`, `PasswordHash` varbinary(32), `PasswordSalt` varbinary(16), `PasswordIterations`, `SecurityStamp`, `CreatedAt`, `UpdatedAt`. Индекс `RoleId,IsActive`. |
| `Products` | `Id` PK, `Name` уникален, `Description`, `TargetAudience`, `Status`, `OwnerId` FK → `Users` (NULL допускается), даты. Индекс `Status,OwnerId`. |
| `DictionaryItems` | `Id` PK; уникальная пара `Category,Code`; `Name`, `SortOrder`, `IsActive`. Категории `ComponentType`, `Priority`, `RiskLevel`, `KpiUnit`. Коды проверяются сервером; изменение/удаление используемого кода запрещено. |
| `Components` | `Id` PK, `ProductId` FK → `Products`, `Name`, `Type` (код справочника), `Description`, `Status`, даты. Уникальная пара `ProductId,Name`, индекс `ProductId,Status`. |
| `Initiatives` | `Id` PK, `ProductId` FK → `Products`, `ComponentId` FK → `Components` (NO ACTION; сервер очищает ссылку в транзакции перед удалением компонента), `Title`, `Description`, `Priority` (код справочника), `Status`, `ProposedBy` FK → `Users`, `ApprovedBy` FK → `Users`, `DecisionAt`, `DecisionComment`, даты. Уникальная пара `ProductId,Title`; индексы `ProductId,Status` и `ComponentId`. CHECK связывает решение со статусом и руководителем. |
| `Tasks` | `Id` PK, `ProductId` FK → `Products`, `InitiativeId` FK → `Initiatives` (SET NULL), `ComponentId` FK → `Components` (SET NULL), `Title`, `Description`, `AssigneeId` и `CreatedBy` FK → `Users`, `Status`, `Priority`, `DueDate`, даты. Уникальная пара `ProductId,Title`; индексы по продукту/статусу/сроку, исполнителю, инициативе, компоненту. |
| `Risks` | `Id` PK, `ProductId` FK → `Products`, `InitiativeId` FK → `Initiatives` (SET NULL), `Title`, `Description`, `Level` (код справочника), `Probability` и `Impact` 1–5, `Mitigation`, `OwnerId` и `CreatedBy` FK → `Users`, `Status`, даты. Уникальная пара `ProductId,Title`; индексы по продукту/статусу и инициативе. |
| `KPI` | `Id` PK, `ProductId` FK → `Products`, `ComponentId` FK → `Components` (SET NULL), `Name`, `Description`, `Unit` (код справочника), `Direction`, даты. Уникальная пара `ProductId,Name`; индекс `ProductId,ComponentId`. |
| `KPIValues` | `Id` PK, `KpiId` FK → `KPI` (ON DELETE CASCADE), `PeriodStart` (первый день месяца), `PlanValue` и `ActualValue` decimal(18,4), `Comment`, `UpdatedBy` FK → `Users`, даты. Уникальная пара `KpiId,PeriodStart`, индекс по периоду; CHECK: хотя бы одно значение задано, значения неотрицательны. |
| `Documents` | `Id` PK, `ProductId` FK → `Products`, `InitiativeId` FK → `Initiatives` (SET NULL), `Title`, `FileName`, `ContentType`, `Content` varbinary(max) до 10 МБ, `UploadedBy` FK → `Users`, `CreatedAt`. Индекс `ProductId,InitiativeId`. |
| `AuditLogs` | `Id` bigint PK, `UserId` FK → `Users` (NULL для анонимных событий), `Action`, `Entity`, `EntityId`, `Details` nvarchar(max), `CreatedAt` UTC. Индексы по времени и пользователю. |

## Правила сравнения кодов справочников

`DictionaryItems.Code` имеет явное правило `Latin1_General_100_CI_AS`, а поля `Components.Type`, `Initiatives.Priority`, `Tasks.Priority`, `Risks.Level` и `KPI.Unit` наследуют правило базы (по умолчанию `Cyrillic_General_100_CI_AS`). Прямое сравнение двух столбцов в JOIN без явного правила вызывает SQL Server 468, даже если таблицы и данные уже существуют. Во всех шести соединениях справочников, включая отчёт KPI, сервер использует `d.Code COLLATE DATABASE_DEFAULT = поле_бизнес_таблицы`. Это работает с уже созданной базой: менять сортировку столбца, удалять базу или повторно выполнять seed для исправления не нужно. `03_Verify.sql` проверяет наличие таблиц/индексов/справочников, но не выполняет запросы приложения; для их проверки используйте интеграционный тест из `docs/testing.md`.

## Статусы и правила

- Продукт/компонент: `Draft`, `Active`, `Archived`.
- Инициатива: `Draft`, `Pending`, `Approved`, `Rejected`. Утверждённые/отклонённые записи требуют `ApprovedBy` и `DecisionAt`; черновик/ожидание — не содержат решения. Удаление утверждённой инициативы разрешено только администратору; сервер проверяет роль и статус в транзакции с блокировкой строки.
- Задача: `New`, `InProgress`, `Done`, `Blocked`.
- Риск: `Open`, `InProgress`, `Closed`.
- KPI: `HigherIsBetter`, `LowerIsBetter`.
- Продукт нельзя удалить при наличии зависимых данных. Пользователи деактивируются, а не удаляются физически, чтобы не терять историю. Удаление KPI каскадно удаляет только его значения; это явно предупреждается в UI.
- Сервер проверяет принадлежность компонента/инициативы выбранному продукту и активность справочников/исполнителей. Удаление компонента очищает необязательные ссылки; удаление инициативы сохраняет задачи, риски и документы с пустой связью.

## Пароли и тестовые данные

PBKDF2-HMAC-SHA256: 210000 итераций, 16 байт случайной соли, 32 байта хеша. В `02_SeedData.sql` хранятся только `0x...` хеши и соли; открытые пароли приведены в README исключительно как демо-доступы. Скрипт не перезаписывает существующих пользователей/пароли. Продукт «Детский», исходные четыре компонента, четыре инициативы в разных статусах, задачи, риски, KPI и документ создаются, если отсутствуют. Модуль добавляет семь специализированных компонентов и по умолчанию 8 вымышленных клиентов, 6 связей, 13 подключений, 3 вклада, 3 карточки, 2 страхования, 4 подарочных назначения/выдачи и историю. Все 21 таблица получают данные; подробные примеры — в [руководстве пользователя](user-manual.md).

## Модуль клиентов

`database/AddClientsModule.sql` добавляет девять таблиц: `Clients`, `ClientRelationships`, `ClientProducts`, `DepositDetails`, `CardDetails`, `InsuranceDetails`, `ComponentServiceSettings`, `GiftCatalog`, `GiftIssuances`. `ClientProducts.ComponentId` ссылается на существующий `Components.Id`; клиенты не удаляются физически. Скрипт не удаляет/не очищает базу и не перезаписывает настройки при повторном запуске. Полные поля, ограничения, индексы, триггеры и семь компонентов: [clients-module.md](clients-module.md).
