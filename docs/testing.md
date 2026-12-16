# Проверка

## 1. База данных

В SSMS выполните `database/01_CreateDatabase.sql`, `database/02_SeedData.sql`, затем `database/03_Verify.sql`. Ожидается:

- 12 таблиц: `Roles`, `Users`, `Products`, `DictionaryItems`, `Components`, `Initiatives`, `Tasks`, `Risks`, `KPI`, `KPIValues`, `Documents`, `AuditLogs`;
- 4 роли и 4 активных демо-пользователя;
- продукт `Детский`, 4 компонента, 4 инициативы, 4 задачи, 2 риска, 3 KPI, 5 значений KPI;
- `PasswordHashesWithWrongLength = 0`.

Повторный запуск seed не дублирует данные и не меняет существующие пароли.

## 2. Автономные тесты

```powershell
dotnet run --project tests/ChildProduct.Server.Tests/ChildProduct.Server.Tests.csproj
```

Проверяются 33 условия: PBKDF2/соль, подпись и срок токена, валидация (включая названия ролей), KPI/проценты, CSV BOM и защита от формул. SQL Server для этих тестов не нужен.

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

Ожидаемое: 200; `/health/database` возвращает `status=ok` только при наличии всех 12 таблиц. Без токена защищённый endpoint возвращает 401; аналитик на `/users` — 403.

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

1. Войдите каждой из четырёх демо-ролей; проверьте, что кнопки недоступных действий скрыты.
2. Менеджер: создайте компонент и черновик инициативы; отправьте на согласование; руководитель утвердит/отклонит.
3. Менеджер: создайте задачу, назначьте исполнителя, измените статус; руководитель может менять статус отдельно.
4. Аналитик: создайте KPI, добавьте план/факт, сформируйте отчёт и экспортируйте CSV.
5. Администратор: проверьте журнал, активируйте нового пользователя, измените отображаемое название роли и добавьте/деактивируйте справочник.
6. Продукт → «Документы»: загрузите небольшой файл, скачайте и сравните содержимое; удаление доступно менеджеру.

## 8. Что проверено в среде разработки

- Решение скомпилировано локально для `net8.0`/`net8.0-windows`: использовались временный SDK 10 и восстановленные зависимости, последовательная сборка `-m:1`; два диагностических правила временных Windows runtime-сборок отключались только параметром сборки (`CA1416`, `CA2252`). В проекте они не отключены.
- Автономный раннер выполнил 33 проверки, все прошли. API запущен локально: `/` и `/api/health` — 200, защищённые `/api/products` и `/api/roles` без токена — 401, некорректный логин — 400.
- SQL-скрипты разобраны парсером T-SQL без синтаксических ошибок; PBKDF2-хеши четырёх демо-паролей проверены отдельно.
- SQL Server Express/SSMS и графический Windows Forms в этой Linux-среде отсутствуют: выполнение SQL, интеграционные сценарии с БД и визуальный запуск клиента не подтверждены; соответствующие инструкции приведены выше.
