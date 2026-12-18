# ChildProduct — «Детский»

Клиент-серверная система управления комплексным банковским продуктом «Детский»: C#, .NET 8, Windows Forms, ASP.NET Core Web API, Microsoft SQL Server Express, ADO.NET (`Microsoft.Data.SqlClient`). Клиент не подключается к БД: только HTTP/JSON к серверу. Исходный `Курсач ПСП.docx` оставлен без изменений; он относится к другой теме и не используется приложением.

## 1. Структура и полные пути

Все пути ниже указаны от корня репозитория `/home/user/kursov` (в Windows — корень клонированного репозитория). Полный исходный код каждого файла находится по этим путям; [полный индекс отдельных файлов](docs/file-index.md) содержит ссылки и абсолютные пути к каждому исходнику и конфигурации.

| Путь | Содержимое |
| --- | --- |
| `/home/user/kursov/ChildProduct.sln` | Решение: два основных проекта, общие контракты и тесты. |
| `/home/user/kursov/Directory.Build.props`, `/home/user/kursov/global.json`, `/home/user/kursov/.gitignore` | Общие настройки, .NET SDK и исключения Git. |
| `/home/user/kursov/.vscode/`, `/home/user/kursov/scripts/wait-for-api.ps1` | Запуск и отладка из VS Code, сборка и ожидание готовности API. |
| `/home/user/kursov/src/ChildProduct.Shared/` | `ChildProduct.Shared.csproj`, `AuditLabels.cs`, `Constants.cs`, `Contracts.cs`, `Validation.cs`. |
| `/home/user/kursov/src/ChildProduct.Server/` | `ChildProduct.Server.csproj`, `Program.cs`, `appsettings.json`, `appsettings.Development.json`, `Properties/launchSettings.json`, `Controllers/`, `Data/`, `Security/`. |
| `/home/user/kursov/src/ChildProduct.Client/` | `ChildProduct.Client.csproj`, `Program.cs`, `ApiClient.cs`, `Ui.cs`, `appsettings.json`, `Forms/`. |
| `/home/user/kursov/database/01_CreateDatabase.sql` | Создание базы, таблиц, ключей, индексов и справочников. |
| `/home/user/kursov/database/02_SeedData.sql` | Базовые демонстрационные пользователи, продукт, компоненты, инициативы, задачи, риски, KPI, документ и аудит. |
| `/home/user/kursov/database/03_Verify.sql` | Проверка всех 21 таблиц, 26 индексов, тестовых данных, связей и хешей. |
| `/home/user/kursov/database/AddClientsModule.sql` | Идемпотентное расширение: клиенты, связи, услуги, подарки, настройки и история; тестовые данные включены по умолчанию. |
| `/home/user/kursov/tests/ChildProduct.Server.Tests/` | `ChildProduct.Server.Tests.csproj`, `Program.cs`, автономные проверки и необязательная интеграционная проверка API/SQL. |
| `/home/user/kursov/docs/architecture.md` | Архитектура, REST API, роли и этапы. |
| `/home/user/kursov/docs/database.md` | Описание таблиц, связей, ограничений и правил. |
| `/home/user/kursov/docs/user-guide.md` | Краткое руководство пользователя. |
| `/home/user/kursov/docs/user-manual.md`, `/home/user/kursov/docs/user-manual.docx` | Отдельное подробное руководство пользователя в Markdown и Word. |
| `/home/user/kursov/docs/testing.md` | Проверка HTTP, ролей и бизнес-правил. |
| `/home/user/kursov/docs/clients-module.md` | Модуль клиентов: SQL, API, роли, UI, отчёты, проверки и список файлов. |

> Обновление интерфейса: разделы инициатив, рисков и KPI убраны из навигации, их исторические данные и API сохранены для совместимости. В задачах неадминистратору доступны только записи, где он назначен исполнителем; администратор видит все задачи. Недоступные разделы и действия отображаются неактивными. Кнопка в меню переключает и запоминает светлую/тёмную тему.
>
> Дополнительные вымышленные клиенты, представители, вклады, подарки и задачи: после `AddClientsModule.sql` выполните `database/04_AdditionalDemoData.sql` в SSMS. Скрипт повторно запускается без намеренного дублирования и не создаёт компоненты; вклады добавляются только при наличии активного компонента вклада. База сама по себе при обновлении кода не заполняется.

## 2. Требования

- Windows 10/11 для запуска WinForms; сервер можно запускать на Windows или Linux.
- .NET SDK 10.0.400 или новее: этого требует текущий C# Dev Kit; `global.json` допускает более новый стабильный SDK, в том числе 11.x. Проекты по-прежнему целятся в `net8.0`/`net8.0-windows`. Для клиента рекомендуется .NET 8 Windows Desktop Runtime; если его нет, настройка `RollForward=Major` разрешает запуск на установленном более новом совместимом runtime.
- SQL Server Express 2019/2022 или новее и SSMS. Для локального запуска по умолчанию используется `localhost\SQLEXPRESS` и Windows Authentication.
- Для первого `dotnet restore` нужен доступ к NuGet; на Windows при установке SDK пакеты обычно доступны через стандартный источник NuGet.

## 2.1. Запуск в VS Code без ручного терминала

1. Установите **Visual Studio Code**, **.NET SDK 10.0.400 или новее** и расширение **C# от Microsoft** (`ms-dotnettools.csharp`). **C# Dev Kit** (`ms-dotnettools.csdevkit`) рекомендуется для удобной работы с решением. VS Code предложит оба расширения при открытии папки; их можно установить через **Extensions**.
2. Откройте в VS Code **корень репозитория** (`File → Open Folder…`), где лежит `ChildProduct.sln`. Если VS Code спросит о доверии папке, разрешите её для этого проекта.
3. Выполните SQL-скрипты из этапа 1 ниже: серверу по-прежнему нужна SQL Server Express и база `ChildProductDB`.
4. Откройте **Run and Debug** (`Ctrl+Shift+D`), выберите **ChildProduct: всё (API + клиент)** и нажмите `F5` или зелёную кнопку запуска. `Ctrl+F5` запускает без отладчика. VS Code сам соберёт решение, запустит API и дождётся ответа `/api/health`; затем откроется окно WinForms. Команды в терминале вводить не нужно.
5. Для остановки нажмите `Shift+F5` или красный квадрат. Общая конфигурация останавливает сервер и клиент вместе.

Можно запускать части отдельно: **ChildProduct: сервер (API)** и **ChildProduct: клиент (WinForms)**. При отдельном запуске клиента сервер должен быть уже доступен по адресу из `src/ChildProduct.Client/appsettings.json`. Для автономных тестов выберите **Terminal → Run Test Task**. Для проверки реального SQL и всех ролей после запуска API выберите **Tasks: Run Task → verify: API + SQL (демо)**; это также запускается из VS Code, без ручного ввода команды.

WinForms работает на **Windows 10/11**. На Linux/macOS можно отлаживать только сервер; окно клиента там не запустится. Логи API доступны в **Debug Console**; обычный терминал при успешном запуске автоматически не открывается.

### Если VS Code пишет `CoreCLR started event` или C# Doctor требует обновить `global.json`

- В репозитории `global.json` уже требует SDK **10.0.400** и допускает более новый стабильный SDK, например **11.0.101**. После получения изменений выполните в VS Code **Developer: Reload Window**.
- Проекты остаются на `.NET 8`; для точного соответствия установите **.NET 8 Windows Desktop Runtime**. Если установлен только более новый runtime, `RollForward=Major` и `DOTNET_ROLL_FORWARD=Major` позволяют запустить приложение на нём.
- Конфигурация клиента запускает `ChildProduct.Client.dll`, созданный сборкой; если файл отсутствует, выполните **Tasks: Run Build Task** и проверьте ошибки сборки.
- Если ошибка остаётся, откройте **View → Debug Console** и сохраните первое сообщение запуска. Оно покажет, отсутствует ли runtime, не удалось ли найти сборку или завершился ли сам процесс.

### Если таблицы пусты или появляется «База данных недоступна»

- Клиент обращается к API, а API — к SQL Server. Ответ 200 от `/api/health` означает, что работает только API; он не подтверждает доступность SQL.
- В SSMS выполните `database/01_CreateDatabase.sql` целиком, затем `02_SeedData.sql`, `AddClientsModule.sql` и `03_Verify.sql`. В старой версии скрипта в строках справочника `Service` и `Digital` не хватало кодов: это могло остановить создание таблиц, которые идут после справочника. Исправленный скрипт можно выполнить повторно; он не удаляет данные и создаст пропущенные таблицы. Индексы также создаются только при отсутствии: сообщения редактора «индекс уже существует» при повторном открытии старой версии не требуют удаления базы. В диагностике API при SQL-коде 208 указывается отсутствующая таблица, если она известна. При ошибке входа или сети проверьте экземпляр, службу SQL Server/SQL Server Browser и права Windows-пользователя, от имени которого запущен VS Code.
- Если `03_Verify.sql` уже показывает все таблицы и данные, но вкладки «Компоненты», «Инициативы», «Задачи», «Риски», «KPI» дают 503 и в Debug Console есть **SQL 468** (`Cannot resolve the collation conflict`), причина — разные правила сравнения `DictionaryItems.Code` (`Latin1_General_100_CI_AS`) и кодов бизнес-таблиц (`Cyrillic_General_100_CI_AS`). Запросы сервера исправлены через `d.Code COLLATE DATABASE_DEFAULT`; это также касается отчётов. Получите последнюю версию и перезапустите API и клиент через `F5`. Повторно выполнять SQL или удалять базу для этого исправления не нужно. Клиент показывает отдельную подсказку для 468, если запущена старая версия сервера.
- Если ошибка остаётся, в VS Code откройте **View → Debug Console**, выберите сессию **ChildProduct: сервер (API)** и сохраните первое сообщение `Ошибка SQL Server (код …)` вместе с текстом исключения. Не присылайте пароли или полную строку подключения с секретами.

## 3. Этап 1 — база данных

1. Запустите SSMS и подключитесь к `localhost\SQLEXPRESS` (или своему экземпляру).
2. Откройте `database/01_CreateDatabase.sql`, выполните целиком (`F5`). Скрипт создаёт `ChildProductDB`, если её нет, и не удаляет данные.
3. Выполните `database/02_SeedData.sql` целиком. Повторный запуск не перезаписывает существующих пользователей/пароли и не дублирует данные.
4. Выполните `database/AddClientsModule.sql` целиком после базовой схемы/seed. Он добавляет девять таблиц, семь компонентов/настроек, четыре позиции каталога и вымышленные клиенты/связи/услуги/историю. По умолчанию: 8 клиентов, 6 связей, 13 подключений (3 вклада, 3 карточки, 2 страхования, 4 подарка, 1 родительский контроль). Данные не перезаписываются и не дублируются; для схемы без фикстур можно установить `@SeedDemoClients=0` перед выполнением.
5. Выполните `database/03_Verify.sql`: результаты `MissingTable`, `MissingIndex`, `MissingDictionaryCode`, `EmptyTable`, `MissingDemoData` и `DataIntegrityIssues` должны быть пусты; далее показаны все 21 таблица, количество строк и отдельные фикстуры. Ожидаются 26 дополнительных индексов (16 базовых + 10 модуля), 4 роли, 13 справочных значений, продукт «Детский», 11 компонентов, инициативы, задачи, риски, KPI, значения и `PasswordHashesWithWrongLength = 0`. Скрипт явно переключается на `ChildProductDB`; если в обозревателе выбрана другая база, её удалять не нужно.

Для командной строки SSMS/SQL Server (необязательно, если скрипты уже выполнены через SSMS):

```powershell
sqlcmd -S "localhost\SQLEXPRESS" -E -b -i database/01_CreateDatabase.sql
sqlcmd -S "localhost\SQLEXPRESS" -E -b -i database/02_SeedData.sql
sqlcmd -S "localhost\SQLEXPRESS" -E -b -i database/AddClientsModule.sql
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

Ожидается `{"status":"ok","application":"ChildProduct.Server"}`. Этот endpoint проверяет процесс, не БД. Для проверки БД войдите администратором и вызовите `GET /api/health/database` (см. `docs/testing.md`); если схема неполная, ответ 503 перечислит отсутствующие таблицы в `missingTables`.

Настройки: `src/ChildProduct.Server/appsettings.json`. Строка подключения по умолчанию:

```text
Server=localhost\SQLEXPRESS;Database=ChildProductDB;Integrated Security=true;Encrypt=true;TrustServerCertificate=true;Connect Timeout=10;
```

Для другого экземпляра/SQL-учётной записи задайте переменную окружения `ConnectionStrings__ChildProductDB` (двойное подчёркивание) или измените строку в `src/ChildProduct.Server/appsettings.json`. Используйте тот же экземпляр, к которому подключаетесь в SSMS; `localhost\SQLEXPRESS` и `localhost` (экземпляр по умолчанию) — разные адреса. Для Production задайте `Auth__SigningKey` длиной не менее 32 байт; без него сервер не стартует в Production. В Development при пустом ключе генерируется случайный ключ на время процесса; после перезапуска требуется повторный вход. Не храните реальные секреты в Git.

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

В форме входа можно изменить «Адрес сервера» (API); по умолчанию он берётся из `src/ChildProduct.Client/appsettings.json`. Для клиента на другом компьютере укажите адрес сервера, например `http://192.168.1.10:5080/`; `localhost` означает компьютер самого клиента. Клиент не содержит строки подключения к SQL. В окне входа нет подсказки про README; демонстрационные учётные записи приведены выше.

## 6. Проверка всего решения и тестов

```powershell
dotnet restore ChildProduct.sln
dotnet build ChildProduct.sln
dotnet run --project tests/ChildProduct.Server.Tests/ChildProduct.Server.Tests.csproj
```

Тестовый проект — исполняемый тестовый раннер без дополнительных NuGet-пакетов; 147 автономных проверок покрывают PBKDF2, подпись токена, валидацию, KPI, отчёт, CSV, повторный вход/смену адреса клиента, диагностику SQL 468, сравнение кодов справочников в запросах, русские надписи и корректность INSERT/справочников/индексов в SQL-скриптах. Для проверки реальной БД и четырёх ролей запустите API, затем задачу **verify: API + SQL (демо)** или команду ниже; подробности — `docs/testing.md` и `docs/clients-module.md`. Для полного сценария модуля добавьте `--clients`; он использует только вымышленные записи.

```powershell
dotnet run --project tests/ChildProduct.Server.Tests/ChildProduct.Server.Tests.csproj -- --integration --expect-demo-data
```

## 7. Роли и функциональность

- Администратор: пользователи, назначение ролей и изменение их отображаемых названий, справочники, журнал; исключительное удаление утверждённых инициатив; просмотр клиентов.
- Руководитель: просмотр, согласование/отклонение инициатив, контроль статусов задач, отчёты и KPI; просмотр клиентов и подключённых услуг.
- Менеджер продукта: паспорт, компоненты, инициативы, задачи, риски, документы; подача/отзыв инициатив; управление клиентами, связями, услугами, настройками и подарками.
- Аналитик: просмотр, KPI, план/факт, отчёты и CSV; просмотр клиентов/услуг и анализ.

Полная матрица, REST API и бизнес-процессы: `docs/architecture.md`. Краткие пользовательские сценарии: `docs/user-guide.md`. **Отдельное руководство пользователя:** [Markdown](docs/user-manual.md) · [Word (.docx)](docs/user-manual.docx).

## 8. Модуль клиентов

Полная реализация, отдельный SQL, API, роли, отчёты, настройки, список файлов и инструкции проверки: [docs/clients-module.md](docs/clients-module.md). Официальный источник для учебной аналогии: [Беларусбанк — комплексный продукт «Детский»](https://belarusbank.by/fizicheskim_licam/kompleksnyy_produkt_detskiy/). Реальные банковские операции не выполняются.
