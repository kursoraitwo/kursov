/* Дополнительные вымышленные учебные данные. Запускать после AddClientsModule.sql.
   Идемпотентный скрипт не меняет существующие записи и компоненты. */
USE [ChildProductDB];
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.Clients',N'U') IS NULL OR OBJECT_ID(N'dbo.ComponentServiceSettings',N'U') IS NULL
    THROW 51000, N'Сначала выполните базовые скрипты и AddClientsModule.sql.', 1;
BEGIN TRANSACTION;
DECLARE @actor int=(SELECT Id FROM dbo.Users WHERE Login=N'manager');
DECLARE @product int=(SELECT MIN(Id) FROM dbo.Products WHERE Name=N'Детский');
IF @actor IS NULL OR @product IS NULL THROW 51001, N'Отсутствуют демонстрационный менеджер или продукт. Выполните 02_SeedData.sql.', 1;

/* 40 семей: фамилии специально помечены как учебные, телефоны не используются. */
DECLARE @families TABLE(n int PRIMARY KEY, childName nvarchar(100), parentName nvarchar(100));
;WITH numbers AS (SELECT 1 AS n UNION ALL SELECT n+1 FROM numbers WHERE n<40)
INSERT @families SELECT n,
    CASE n%8 WHEN 0 THEN N'Александр' WHEN 1 THEN N'Анна' WHEN 2 THEN N'Михаил' WHEN 3 THEN N'Ева' WHEN 4 THEN N'Максим' WHEN 5 THEN N'София' WHEN 6 THEN N'Матвей' ELSE N'Алиса' END,
    CASE n%6 WHEN 0 THEN N'Елена' WHEN 1 THEN N'Мария' WHEN 2 THEN N'Ирина' WHEN 3 THEN N'Ольга' WHEN 4 THEN N'Светлана' ELSE N'Наталья' END
FROM numbers OPTION(MAXRECURSION 40);
INSERT dbo.Clients(LastName,FirstName,BirthDate,ClientType,Phone,Status)
SELECT CONCAT(N'УчебнаяСемья',RIGHT(CONCAT('00',n),2)),childName,DATEFROMPARTS(2009+n%14,1+n%12,1+n%27),N'Child',NULL,N'Active'
FROM @families f WHERE NOT EXISTS (SELECT 1 FROM dbo.Clients c WHERE c.LastName=CONCAT(N'УчебнаяСемья',RIGHT(CONCAT('00',f.n),2)) AND c.FirstName=f.childName AND c.ClientType=N'Child');
INSERT dbo.Clients(LastName,FirstName,BirthDate,ClientType,Phone,Status)
SELECT CONCAT(N'УчебнаяСемья',RIGHT(CONCAT('00',n),2)),parentName,DATEFROMPARTS(1978+n%16,1+n%12,1+n%27),N'Parent',NULL,N'Active'
FROM @families f WHERE NOT EXISTS (SELECT 1 FROM dbo.Clients c WHERE c.LastName=CONCAT(N'УчебнаяСемья',RIGHT(CONCAT('00',f.n),2)) AND c.FirstName=f.parentName AND c.ClientType=N'Parent');
DECLARE @pairs TABLE(n int PRIMARY KEY, child int, parent int);
INSERT @pairs SELECT f.n,
 (SELECT MIN(c.ClientId) FROM dbo.Clients c WHERE c.LastName=CONCAT(N'УчебнаяСемья',RIGHT(CONCAT('00',f.n),2)) AND c.FirstName=f.childName AND c.ClientType=N'Child'),
 (SELECT MIN(c.ClientId) FROM dbo.Clients c WHERE c.LastName=CONCAT(N'УчебнаяСемья',RIGHT(CONCAT('00',f.n),2)) AND c.FirstName=f.parentName AND c.ClientType=N'Parent') FROM @families f;
INSERT dbo.ClientRelationships(ChildClientId,ParentClientId,RelationshipType,IsLegalRepresentative)
SELECT p.child,p.parent,N'Mother',1 FROM @pairs p
WHERE NOT EXISTS(SELECT 1 FROM dbo.ClientRelationships r WHERE r.ChildClientId=p.child AND r.ParentClientId=p.parent)
AND EXISTS(SELECT 1 FROM dbo.Clients c WHERE c.ClientId=p.child AND c.Status=N'Active')
AND EXISTS(SELECT 1 FROM dbo.Clients c WHERE c.ClientId=p.parent AND c.Status=N'Active');

/* Вклады используют существующий компонент; если он отсутствует или отключён, они пропускаются. */
DECLARE @deposit int=(SELECT MIN(c.Id) FROM dbo.Components c JOIN dbo.ComponentServiceSettings s ON s.ComponentId=c.Id WHERE c.ProductId=@product AND c.Status=N'Active' AND s.ServiceCategory=N'Deposit');
DECLARE @created TABLE(ClientProductId int,ClientId int);
IF @deposit IS NOT NULL
BEGIN
 INSERT dbo.ClientProducts(ClientId,ComponentId,StartDate,EndDate,Status,ServiceStatus,CreatedByUserId)
 OUTPUT inserted.ClientProductId,inserted.ClientId INTO @created
 SELECT p.child,@deposit,'20260101','20270101',N'Active',N'Open',@actor FROM @pairs p
 WHERE p.n%2=0 AND EXISTS(SELECT 1 FROM dbo.Clients c WHERE c.ClientId=p.child AND c.Status=N'Active') AND EXISTS(SELECT 1 FROM dbo.Clients c WHERE c.ClientId=p.parent AND c.Status=N'Active') AND EXISTS(SELECT 1 FROM dbo.ClientRelationships r WHERE r.ChildClientId=p.child AND r.ParentClientId=p.parent AND r.IsLegalRepresentative=1)
 AND NOT EXISTS(SELECT 1 FROM dbo.ClientProducts cp WHERE cp.ClientId=p.child AND cp.ComponentId=@deposit AND cp.StartDate='20260101');
 INSERT dbo.DepositDetails(ClientProductId,DepositName,Currency,InitialAmount,InterestRate,TermMonths,ReplenishmentAllowed,CapitalizationPeriod,RepresentativeClientId,OpenedByUserId)
 SELECT x.ClientProductId,N'Учебный накопительный вклад',CASE WHEN p.n%4=0 THEN N'RUB' ELSE N'BYN' END,100+p.n*25,5.0,12,1,N'Monthly',p.parent,@actor FROM @created x JOIN @pairs p ON p.child=x.ClientId;
 INSERT dbo.AuditLogs(UserId,Action,Entity,EntityId,Details)
 SELECT @actor,N'ClientProductCreated',N'ClientProducts',CONVERT(nvarchar(80),x.ClientProductId),N'{"source":"additional-demo"}' FROM @created x;
END;
DECLARE @gifts TABLE(Name nvarchar(200),AgeCategory nvarchar(100),MinAge int,MaxAge int);
INSERT @gifts VALUES (N'Детская книга',N'3–12 лет',3,12),(N'Набор карандашей',N'4–12 лет',4,12),(N'Настольная игра',N'6–17 лет',6,17),(N'Рюкзак',N'7–17 лет',7,17),(N'Блокнот',N'10–17 лет',10,17),(N'Развивающая головоломка',N'5–14 лет',5,14);
INSERT dbo.GiftCatalog(Name,AgeCategory,MinAge,MaxAge) SELECT g.Name,g.AgeCategory,g.MinAge,g.MaxAge FROM @gifts g WHERE NOT EXISTS(SELECT 1 FROM dbo.GiftCatalog x WHERE x.Name=g.Name);

DECLARE @tasks TABLE(Title nvarchar(250),Login nvarchar(64),Status nvarchar(24),Priority nvarchar(20));
INSERT @tasks VALUES
(N'Проверить карточки новых клиентов',N'manager',N'New',N'High'),
(N'Подготовить консультации по вкладам',N'manager',N'InProgress',N'Medium'),
(N'Обновить информацию о подарках',N'manager',N'New',N'Low'),
(N'Проверить связи представителей',N'analyst',N'New',N'High'),
(N'Проанализировать подключения услуг',N'analyst',N'InProgress',N'Medium'),
(N'Составить отчёт по клиентам',N'analyst',N'New',N'Medium'),
(N'Проверить итоги работы с клиентами',N'head',N'New',N'High'),
(N'Рассмотреть результаты отчёта',N'head',N'InProgress',N'Medium'),
(N'Проверить учётные записи сотрудников',N'admin',N'New',N'High');
INSERT dbo.Tasks(ProductId,Title,Description,AssigneeId,CreatedBy,Status,Priority,DueDate)
SELECT @product,t.Title,N'Демонстрационная задача для учебной базы.',u.Id,@actor,t.Status,t.Priority,DATEADD(day,30,CONVERT(date,GETDATE())) FROM @tasks t JOIN dbo.Users u ON u.Login COLLATE DATABASE_DEFAULT=t.Login COLLATE DATABASE_DEFAULT
WHERE NOT EXISTS(SELECT 1 FROM dbo.Tasks x WHERE x.ProductId=@product AND x.Title=t.Title AND x.CreatedBy=@actor);
COMMIT TRANSACTION;
PRINT N'Дополнительные вымышленные данные добавлены. Компоненты и существующие записи не изменены.';
GO
