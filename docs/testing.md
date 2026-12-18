# Проверка

## 1. База данных

В SSMS выполните `database/01_CreateDatabase.sql`, `database/02_SeedData.sql`, `database/AddClientsModule.sql`, затем `database/03_Verify.sql`. Ожидается:

- результат `MissingTable` пуст; 21 таблица схемы `dbo`: 12 базовых и 9 модуля;
- результат `MissingIndex` пуст; 26 дополнительных индексов (16 базовых + 10 модуля), созданных только при отсутствии;
- результат `MissingDictionaryCode` пуст; 13 справочных значений, включая `ComponentType/Service` и `ComponentType/Digital`;
- 4 роли и 4 активных демо-пользователя;
- продукт `Детский`, 11 компонентов, 4 инициативы, 4 задачи, 2 риска, 3 KPI, 5 значений KPI;
- 8 вымышленных клиентов, 6 связей, 13 подключений, 3 вклада, 3 карточки, 2 страхования, 7 настроек, 4 позиции каталога и 4 назначения/выдачи подарков;
- `EmptyTable`, `MissingDemoData`, `DataIntegrityIssues` пусты; `PasswordHashesWithWrongLength = 0`.

Повторный запуск seed не дублирует данные и не меняет существующие пароли.

## 2. Автономные тесты

```powershell
dotnet run --project tests/ChildProduct.Server.Tests/ChildProduct.Server.Tests.csproj
```

Проверяются 147 автономных условий: PBKDF2/соль, подпись и срок токена, валидация (включая названия ролей), KPI/проценты, CSV BOM и защита от формул, повторный вход и смена адреса HTTP-клиента, типы SQL-параметров, список таблиц, диагностика SQL 468, все шесть JOIN со справочниками, русские надписи/журнал, отсутствие подсказки README в окне входа, соответствие столбцов/значений INSERT и повторное создание индексов в SQL-скриптах. SQL Server для этих тестов не нужен.

## 3. HTTP и роли (PowerShell)

Запустите сервер в отдельном терминале. Примеры ниже используют встроенный `Invoke-RestMethod` и не требуют дополнительных инструментов.

```powershell
$base = 'http://localhost:5080/api'
Invoke-RestMethod "$base/health"

function Login($name,$password) {
  $body = @{ login=$name; password=$password } | ConvertTo-Json
  Invoke-RestMethod -Method Post -Uri "$base/auth/login" -ContentType 'application/json' -Body $body
}
$admin = Login 'admin' 'Admin123!'
$head = Login 'head' 'Head123!'
$manager = Login 'manager' 'Manager123!'
$analyst = Login 'analyst' 'Analyst123!'
$adminHeaders = @{ Authorization = "Bearer $($admin.token)" }
$headHeaders = @{ Authorization = "Bearer $($head.token)" }
$managerHeaders = @{ Authorization = "Bearer $($manager.token)" }
$analystHeaders = @{ Authorization = "Bearer $($analyst.token)" }

Invoke-RestMethod "$base/health/database" -Headers $adminHeaders
Invoke-RestMethod "$base/products" -Headers $managerHeaders
Invoke-RestMethod "$base/users" -Headers $adminHeaders
Invoke-RestMethod "$base/audit" -Headers $adminHeaders
```

Ожидаемое: 200; `/health/database` возвращает `status=ok` только при наличии всех 21 таблиц в схеме `dbo`. Если таблицы отсутствуют, ответ 503 содержит `missingTables`, код `database_schema_missing` и подсказку. Без токена защищённый endpoint возвращает 401; аналитик на `/users` — 403.

Автоматическая проверка реального SQL (API должен быть уже запущен):

```powershell
dotnet run --project tests/ChildProduct.Server.Tests/ChildProduct.Server.Tests.csproj -- --integration --expect-demo-data
```

Или в VS Code: **Tasks: Run Task → verify: API + SQL (демо)**. Проверяются вход и выход четырёх демо-ролей, повторный вход, все бизнес-таблицы с пустыми и заполненными фильтрами, детальные GET по каждой из пяти вкладок, KPIValues, документы, справочники, отчёты, административный доступ и схема. `--expect-demo-data` дополнительно проверяет наличие демонстрационных записей, совпадение русских названий справочников в пяти вкладках и в отчёте за октябрь–декабрь 2026; уберите его для собственной непустой или пустой базы. Если демо-пароли изменены, можно передать их через переменные `CHILDPRODUCT_ADMIN_PASSWORD`, `CHILDPRODUCT_HEAD_PASSWORD`, `CHILDPRODUCT_MANAGER_PASSWORD`, `CHILDPRODUCT_ANALYST_PASSWORD`. Для другого адреса API добавьте `--url http://host:port/`.

## 4. Инициативы и защита удаления

```powershell
$product = (Invoke-RestMethod "$base/products" -Headers $managerHeaders | Where-Object name -eq 'Детский')[0]
$initiative = Invoke-RestMethod -Method Post -Uri "$base/initiatives" -Headers $managerHeaders -ContentType 'application/json' -Body (@{ productId=$product.id; title='Тест согласования'; description='Проверка'; priority='Medium' } | ConvertTo-Json)
Invoke-RestMethod -Method Post -Uri "$base/initiatives/$($initiative.id)/submit" -Headers $managerHeaders
Invoke-RestMethod -Method Post -Uri "$base/initiatives/$($initiative.id)/decision" -Headers $headHeaders -ContentType 'application/json' -Body (@{ decision='Approved'; comment='Проверено' } | ConvertTo-Json)
try { Invoke-RestMethod -Method Delete -Uri "$base/initiatives/$($initiative.id)" -Headers $managerHeaders } catch { $_.Exception.Response.StatusCode.value__ }
Invoke-RestMethod -Method Delete -Uri "$base/initiatives/$($initiative.id)" -Headers $adminHeaders
```

Ожидаемое: менеджер получает 403 на удаление утверждённой инициативы; администратор удаляет её (204), событие записывается в журнал. Для отклонения `decision='Rejected'` без комментария — 400. Повторная подача после отклонения доступна менеджеру.

## 5. KPI и отчёты

```powershell
$kpi = Invoke-RestMethod -Method Post -Uri "$base/kpi" -Headers $analystHeaders -ContentType 'application/json' -Body (@{ productId=$product.id; name='Тест KPI'; unit='Count'; direction='HigherIsBetter' } | ConvertTo-Json)
$value = Invoke-RestMethod -Method Post -Uri "$base/kpi/$($kpi.id)/values" -Headers $analystHeaders -ContentType 'application/json' -Body (@{ periodStart='2026-12-16'; planValue=100; actualValue=120 } | ConvertTo-Json)
$value.periodStart  # 2026-12-01
Invoke-RestMethod "$base/reports/summary?productId=$($product.id)&from=2026-12-01&to=2026-12-31" -Headers $headHeaders
Invoke-RestMethod -Method Delete -Uri "$base/kpi/$($kpi.id)" -Headers $analystHeaders
```

Дубликат месяца возвращает 409; отсутствие плана и факта — 400. В отчёте достижение 120% для 120/100 при `HigherIsBetter`.

## 6. Регистрация и пользователь

1. `POST /auth/register` с `login`, `fullName`, `password` — 201, роль `Analyst`, `IsActive=false`.
2. Вход до активации — 401.
3. Администратор: `GET /users`, затем `PUT /users/{id}` с `login`, `fullName`, `roleId`, `isActive=true`; `password` можно опустить.
4. Вход после активации — 200. Попытка деактивировать последнего активного администратора — 409.

## 7. Windows Forms

1. Войдите каждой из четырёх демо-ролей по очереди, нажимая «Выйти» между входами, не закрывая приложение; проверьте, что кнопки недоступных действий скрыты. Повторите вход под тем же адресом API и попробуйте изменить адрес перед новым входом.
2. Менеджер: создайте компонент и черновик инициативы; отправьте на согласование; руководитель утвердит/отклонит.
3. Менеджер: создайте задачу, назначьте исполнителя, измените статус; руководитель может менять статус отдельно.
4. Аналитик: создайте KPI, добавьте план/факт, сформируйте отчёт и экспортируйте CSV.
5. Администратор: проверьте журнал, активируйте нового пользователя, измените отображаемое название роли и добавьте/деактивируйте справочник.
6. Продукт → «Документы»: загрузите небольшой файл, скачайте и сравните содержимое; удаление доступно менеджеру.
7. Откройте «Компоненты», «Инициативы», «Задачи», «Риски» и «KPI»; при недоступной БД форма должна сообщить причину, а не показывать ошибку загрузки как пустую таблицу. После восстановления SQL нажмите «Обновить». Если база уже проверена, а сервер возвращает 468, обновите приложение и перезапустите API через `F5`; удалять базу не нужно.
8. В окне входа нет нижней подсказки про README. В «Справочниках» категории и известные коды показаны по-русски (системный код сохранён в скобках); в «Ролях» аналогично, в «Журнале действий» действия, объекты и известные поля деталей переведены. Логины и пользовательские коды остаются без изменений.

## 8. Что проверено в среде разработки

- Решение скомпилировано локально для `net8.0`/`net8.0-windows`: использовались временный SDK 10 и восстановленные зависимости, последовательная сборка `-m:1`; два диагностических правила временных Windows runtime-сборок отключались только параметром сборки (`CA1416`, `CA2252`). В проекте они не отключены.
- Автономный раннер выполнил 147 проверок SQL/данных, ролей, отчётов и клиента; все прошли. API запущен локально: `/` и `/api/health` — 200, защищённые `/api/products` и `/api/roles` без токена — 401, некорректный логин — 400.
- SQL-скрипты разобраны парсером T-SQL без синтаксических ошибок; отдельная проверка INSERT обнаружила и предотвратила повторение ошибки с пропущенными кодами `Service` и `Digital`; PBKDF2-хеши четырёх демо-паролей проверены отдельно.
- При попытке входа с корректным форматом без SQL Server API вернул 503 с кодом `database_connection_failed` и подсказкой; это подтверждает обработку сетевой ошибки SQL без раскрытия строки подключения.
- SQL Server Express/SSMS и графический Windows Forms в этой Linux-среде отсутствуют: выполнение SQL, интеграционные сценарии с БД и визуальный запуск клиента не подтверждены; соответствующие инструкции приведены выше.

## Модуль клиентов

После `database/AddClientsModule.sql` проверьте девять таблиц и семь компонентов в конце скрипта; `03_Verify.sql` дополнительно проверяет все 21 таблицу, 26 индексов, минимумы и целостность данных. `GET /api/clients` доступен всем четырём ролям; `GET /api/clientproducts`, `/api/gifts/catalog`, `/api/reports/clients` — Head/ProductManager/Analyst; мутации — только ProductManager. Для полного сценария с вымышленными данными добавьте `--clients` к команде интеграции. Он проверяет связи, два вклада, карточки, страхование, подарок, аудит, отчёт и деактивацию без физического удаления клиентов. Подробности: [clients-module.md](clients-module.md).
