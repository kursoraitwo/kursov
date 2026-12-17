/* Демонстрационные данные. Выполнять после 01_CreateDatabase.sql.
   Скрипт не перезаписывает существующих пользователей/пароли и не удаляет данные.
   Хеши: PBKDF2-HMAC-SHA256, 210000 итераций, 16 байт соли, 32 байта результата.
   Демонстрационные пароли приведены в README.md и docs/user-manual.md. */
SET NOCOUNT ON;
SET XACT_ABORT ON;
USE [ChildProductDB];
GO
BEGIN TRANSACTION;
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Login=N'admin')
    INSERT dbo.Users(Login,FullName,RoleId,PasswordHash,PasswordSalt,PasswordIterations,IsActive) VALUES(N'admin',N'Администратор системы',1,0x376BCE84EF76A3C46D8916473E55A725A973B8E436AF6E1A46C53C0DF7923E79,0xB3AF0258D5DF7218B4282AC641BE5D9A,210000,1);
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Login=N'head')
    INSERT dbo.Users(Login,FullName,RoleId,PasswordHash,PasswordSalt,PasswordIterations,IsActive) VALUES(N'head',N'Ирина Петрова',2,0xEB84058E83882B376BB4A6A0E39EDD692E31D0E9EE1CDE6B7EAA2C027CFA61D6,0x1201DBCBE54F663DD25042481E39C0B8,210000,1);
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Login=N'manager')
    INSERT dbo.Users(Login,FullName,RoleId,PasswordHash,PasswordSalt,PasswordIterations,IsActive) VALUES(N'manager',N'Алексей Смирнов',3,0xB8609019B4EB7ED543EEE65DC573A750AF1388F664E3EB70D4766815EA1F1277,0xD999C501EC5620E9D8FC80FA3538516A,210000,1);
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Login=N'analyst')
    INSERT dbo.Users(Login,FullName,RoleId,PasswordHash,PasswordSalt,PasswordIterations,IsActive) VALUES(N'analyst',N'Мария Иванова',4,0x0481EE78347FEA08C48C51DEC5E9C6946A1C24F091A125D0EB8A00BD3707FE0C,0x895E291B0BBC75CF4D9CCBECD4FE2D58,210000,1);

DECLARE @Admin int=(SELECT Id FROM dbo.Users WHERE Login=N'admin');
DECLARE @Head int=(SELECT Id FROM dbo.Users WHERE Login=N'head');
DECLARE @Manager int=(SELECT Id FROM dbo.Users WHERE Login=N'manager');
DECLARE @Analyst int=(SELECT Id FROM dbo.Users WHERE Login=N'analyst');
IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Name=N'Детский')
    INSERT dbo.Products(Name,Description,TargetAudience,Status,OwnerId) VALUES(N'Детский',N'Комплексный банковский продукт для детей и родителей: карта, накопительный счёт и родительский контроль.',N'Дети от 6 до 17 лет и их законные представители',N'Active',@Manager);
DECLARE @Product int=(SELECT Id FROM dbo.Products WHERE Name=N'Детский');
IF NOT EXISTS (SELECT 1 FROM dbo.Components WHERE ProductId=@Product AND Name=N'Детская банковская карта')
    INSERT dbo.Components(ProductId,Name,Type,Description,Status) VALUES(@Product,N'Детская банковская карта',N'Card',N'Карта с лимитами и уведомлениями родителям.',N'Active');
IF NOT EXISTS (SELECT 1 FROM dbo.Components WHERE ProductId=@Product AND Name=N'Накопительный счёт')
    INSERT dbo.Components(ProductId,Name,Type,Description,Status) VALUES(@Product,N'Накопительный счёт',N'Account',N'Накопления с целями и начислением процентов.',N'Active');
IF NOT EXISTS (SELECT 1 FROM dbo.Components WHERE ProductId=@Product AND Name=N'Родительский контроль')
    INSERT dbo.Components(ProductId,Name,Type,Description,Status) VALUES(@Product,N'Родительский контроль',N'Service',N'Настройка лимитов и контроль операций.',N'Active');
IF NOT EXISTS (SELECT 1 FROM dbo.Components WHERE ProductId=@Product AND Name=N'Мобильное приложение')
    INSERT dbo.Components(ProductId,Name,Type,Description,Status) VALUES(@Product,N'Мобильное приложение',N'Digital',N'Цифровой канал для ребёнка и родителя.',N'Draft');
DECLARE @Card int=(SELECT Id FROM dbo.Components WHERE ProductId=@Product AND Name=N'Детская банковская карта');
DECLARE @Account int=(SELECT Id FROM dbo.Components WHERE ProductId=@Product AND Name=N'Накопительный счёт');
DECLARE @Control int=(SELECT Id FROM dbo.Components WHERE ProductId=@Product AND Name=N'Родительский контроль');
DECLARE @Digital int=(SELECT Id FROM dbo.Components WHERE ProductId=@Product AND Name=N'Мобильное приложение');
IF NOT EXISTS (SELECT 1 FROM dbo.Initiatives WHERE ProductId=@Product AND Title=N'Запуск семейной карты')
    INSERT dbo.Initiatives(ProductId,ComponentId,Title,Description,Priority,Status,ProposedBy,ApprovedBy,DecisionAt,DecisionComment) VALUES(@Product,@Card,N'Запуск семейной карты',N'Расширение продукта на семейные сценарии.',N'High',N'Approved',@Manager,@Head,SYSUTCDATETIME(),N'Согласовано для пилота.');
IF NOT EXISTS (SELECT 1 FROM dbo.Initiatives WHERE ProductId=@Product AND Title=N'Новые цели накоплений')
    INSERT dbo.Initiatives(ProductId,ComponentId,Title,Description,Priority,Status,ProposedBy) VALUES(@Product,@Account,N'Новые цели накоплений',N'Визуальные цели для детских накоплений.',N'Medium',N'Pending',@Manager);
IF NOT EXISTS (SELECT 1 FROM dbo.Initiatives WHERE ProductId=@Product AND Title=N'Уведомления о лимитах')
    INSERT dbo.Initiatives(ProductId,ComponentId,Title,Description,Priority,Status,ProposedBy) VALUES(@Product,@Control,N'Уведомления о лимитах',N'Настройка push-уведомлений при достижении лимита.',N'Medium',N'Draft',@Manager);
IF NOT EXISTS (SELECT 1 FROM dbo.Initiatives WHERE ProductId=@Product AND Title=N'Игровой маркетплейс')
    INSERT dbo.Initiatives(ProductId,ComponentId,Title,Description,Priority,Status,ProposedBy,ApprovedBy,DecisionAt,DecisionComment) VALUES(@Product,@Digital,N'Игровой маркетплейс',N'Интеграция с игровыми покупками.',N'Low',N'Rejected',@Manager,@Head,SYSUTCDATETIME(),N'Не соответствует приоритетам и требованиям безопасности.');
DECLARE @Family int=(SELECT Id FROM dbo.Initiatives WHERE ProductId=@Product AND Title=N'Запуск семейной карты');
DECLARE @Goals int=(SELECT Id FROM dbo.Initiatives WHERE ProductId=@Product AND Title=N'Новые цели накоплений');
IF NOT EXISTS (SELECT 1 FROM dbo.Tasks WHERE ProductId=@Product AND Title=N'Согласовать тарифы')
    INSERT dbo.Tasks(ProductId,InitiativeId,ComponentId,Title,Description,AssigneeId,CreatedBy,Status,Priority,DueDate) VALUES(@Product,@Family,@Card,N'Согласовать тарифы',N'Проверить тарифы и подготовить изменения.',@Manager,@Manager,N'Done',N'High','20261210');
IF NOT EXISTS (SELECT 1 FROM dbo.Tasks WHERE ProductId=@Product AND Title=N'Подготовить тестовый сценарий')
    INSERT dbo.Tasks(ProductId,InitiativeId,ComponentId,Title,Description,AssigneeId,CreatedBy,Status,Priority,DueDate) VALUES(@Product,@Family,@Card,N'Подготовить тестовый сценарий',N'Проверка открытия карты и лимитов.',@Analyst,@Manager,N'InProgress',N'High','20261222');
IF NOT EXISTS (SELECT 1 FROM dbo.Tasks WHERE ProductId=@Product AND Title=N'Проанализировать цели накоплений')
    INSERT dbo.Tasks(ProductId,InitiativeId,ComponentId,Title,Description,AssigneeId,CreatedBy,Status,Priority,DueDate) VALUES(@Product,@Goals,@Account,N'Проанализировать цели накоплений',N'Подготовить описание сценариев и KPI.',@Analyst,@Manager,N'New',N'Medium','20261228');
IF NOT EXISTS (SELECT 1 FROM dbo.Tasks WHERE ProductId=@Product AND Title=N'Проверить уведомления')
    INSERT dbo.Tasks(ProductId,ComponentId,Title,Description,AssigneeId,CreatedBy,Status,Priority,DueDate) VALUES(@Product,@Control,N'Проверить уведомления',N'Проверить доставку сообщений в мобильном приложении.',@Manager,@Manager,N'Blocked',N'Medium','20261205');
IF NOT EXISTS (SELECT 1 FROM dbo.Risks WHERE ProductId=@Product AND Title=N'Несанкционированные платежи')
    INSERT dbo.Risks(ProductId,InitiativeId,Title,Description,Level,Probability,Impact,Mitigation,OwnerId,Status,CreatedBy) VALUES(@Product,@Family,N'Несанкционированные платежи',N'Риск превышения детских лимитов.',N'High',3,5,N'Двухфакторное подтверждение и лимиты по умолчанию.',@Manager,N'InProgress',@Manager);
IF NOT EXISTS (SELECT 1 FROM dbo.Risks WHERE ProductId=@Product AND Title=N'Задержка интеграции')
    INSERT dbo.Risks(ProductId,InitiativeId,Title,Description,Level,Probability,Impact,Mitigation,OwnerId,Status,CreatedBy) VALUES(@Product,@Goals,N'Задержка интеграции',N'Риск задержки мобильного API.',N'Medium',2,3,N'Согласовать SLA и резервный график.',@Analyst,N'Open',@Manager);
IF NOT EXISTS (SELECT 1 FROM dbo.KPI WHERE ProductId=@Product AND Name=N'Новые клиенты')
    INSERT dbo.KPI(ProductId,ComponentId,Name,Description,Unit,Direction) VALUES(@Product,@Card,N'Новые клиенты',N'Количество новых клиентов в месяц.',N'Count',N'HigherIsBetter');
IF NOT EXISTS (SELECT 1 FROM dbo.KPI WHERE ProductId=@Product AND Name=N'Конверсия заявок')
    INSERT dbo.KPI(ProductId,ComponentId,Name,Description,Unit,Direction) VALUES(@Product,@Digital,N'Конверсия заявок',N'Доля заявок, завершившихся оформлением.',N'Percent',N'HigherIsBetter');
IF NOT EXISTS (SELECT 1 FROM dbo.KPI WHERE ProductId=@Product AND Name=N'Время оформления, мин')
    INSERT dbo.KPI(ProductId,ComponentId,Name,Description,Unit,Direction) VALUES(@Product,@Card,N'Время оформления, мин',N'Среднее время оформления продукта.',N'Count',N'LowerIsBetter');
DECLARE @KNew int=(SELECT Id FROM dbo.KPI WHERE ProductId=@Product AND Name=N'Новые клиенты');
DECLARE @KConv int=(SELECT Id FROM dbo.KPI WHERE ProductId=@Product AND Name=N'Конверсия заявок');
DECLARE @KTime int=(SELECT Id FROM dbo.KPI WHERE ProductId=@Product AND Name=N'Время оформления, мин');
IF NOT EXISTS (SELECT 1 FROM dbo.KPIValues WHERE KpiId=@KNew AND PeriodStart='20261001') INSERT dbo.KPIValues(KpiId,PeriodStart,PlanValue,ActualValue,Comment,UpdatedBy) VALUES(@KNew,'20261001',100,90,N'Первый месяц',@Analyst);
IF NOT EXISTS (SELECT 1 FROM dbo.KPIValues WHERE KpiId=@KNew AND PeriodStart='20261101') INSERT dbo.KPIValues(KpiId,PeriodStart,PlanValue,ActualValue,Comment,UpdatedBy) VALUES(@KNew,'20261101',120,135,N'Пилот',@Analyst);
IF NOT EXISTS (SELECT 1 FROM dbo.KPIValues WHERE KpiId=@KNew AND PeriodStart='20261201') INSERT dbo.KPIValues(KpiId,PeriodStart,PlanValue,ActualValue,Comment,UpdatedBy) VALUES(@KNew,'20261201',150,NULL,N'План декабря',@Analyst);
IF NOT EXISTS (SELECT 1 FROM dbo.KPIValues WHERE KpiId=@KConv AND PeriodStart='20261101') INSERT dbo.KPIValues(KpiId,PeriodStart,PlanValue,ActualValue,Comment,UpdatedBy) VALUES(@KConv,'20261101',30,33.5,N'После улучшения формы',@Analyst);
IF NOT EXISTS (SELECT 1 FROM dbo.KPIValues WHERE KpiId=@KTime AND PeriodStart='20261101') INSERT dbo.KPIValues(KpiId,PeriodStart,PlanValue,ActualValue,Comment,UpdatedBy) VALUES(@KTime,'20261101',20,18,N'Сокращение числа шагов',@Analyst);
IF NOT EXISTS (SELECT 1 FROM dbo.Documents WHERE ProductId=@Product AND Title=N'Паспорт продукта — демонстрация')
    INSERT dbo.Documents(ProductId,InitiativeId,Title,FileName,ContentType,Content,UploadedBy) VALUES(@Product,NULL,N'Паспорт продукта — демонстрация',N'passport-demo.txt',N'text/plain',CONVERT(varbinary(max),N'Комплексный продукт «Детский»: карта, накопительный счёт и родительский контроль.'),@Manager);
IF NOT EXISTS (SELECT 1 FROM dbo.AuditLogs WHERE Action=N'Seed' AND Entity=N'Database')
    INSERT dbo.AuditLogs(UserId,Action,Entity,EntityId,Details) VALUES(@Admin,N'Seed',N'Database',N'ChildProductDB',N'Созданы демонстрационные данные.');
COMMIT TRANSACTION;
PRINT N'Базовые демонстрационные данные готовы. Далее выполните AddClientsModule.sql и 03_Verify.sql; учётные записи описаны в README.md.';
