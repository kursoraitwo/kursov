/* ChildProductDB — модуль клиентов и комплексного продукта «Детский».
   Выполнять целиком в SSMS после database/01_CreateDatabase.sql и database/02_SeedData.sql.
   Скрипт идемпотентен: не удаляет и не пересоздаёт базу, существующие таблицы и данные.
   Все ставки/суммы — учебные; настройки редактируются менеджером. Вымышленные клиенты и услуги добавляются по умолчанию. */
SET NOCOUNT ON;
SET XACT_ABORT ON;
USE [ChildProductDB];
GO
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.Clients',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Clients (
        ClientId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Clients PRIMARY KEY,
        LastName nvarchar(100) NOT NULL,
        FirstName nvarchar(100) NOT NULL,
        BirthDate date NOT NULL,
        ClientType nvarchar(24) NOT NULL,
        Phone nvarchar(30) NULL,
        Status nvarchar(24) NOT NULL CONSTRAINT DF_Clients_Status DEFAULT(N'Active'),
        CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_Clients_Created DEFAULT(SYSUTCDATETIME()),
        UpdatedAt datetime2(7) NOT NULL CONSTRAINT DF_Clients_Updated DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT CK_Clients_Name CHECK (LEN(LTRIM(RTRIM(LastName)))>0 AND LEN(LTRIM(RTRIM(FirstName)))>0),
        CONSTRAINT CK_Clients_Birth CHECK (BirthDate>='19000101'),
        CONSTRAINT CK_Clients_Type CHECK (ClientType IN (N'Child',N'Parent',N'Ребёнок',N'Родитель')),
        CONSTRAINT CK_Clients_Status CHECK (Status IN (N'Active',N'Inactive',N'Активный',N'Неактивный'))
    );
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Clients') AND name=N'IX_Clients_Search')
    EXEC(N'CREATE INDEX IX_Clients_Search ON dbo.Clients(LastName,FirstName) INCLUDE(ClientType,Status,BirthDate)');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Clients') AND name=N'IX_Clients_TypeStatus')
    EXEC(N'CREATE INDEX IX_Clients_TypeStatus ON dbo.Clients(ClientType,Status)');

IF OBJECT_ID(N'dbo.ClientRelationships',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ClientRelationships (
        RelationshipId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ClientRelationships PRIMARY KEY,
        ChildClientId int NOT NULL CONSTRAINT FK_ClientRelationships_Child FOREIGN KEY REFERENCES dbo.Clients(ClientId),
        ParentClientId int NOT NULL CONSTRAINT FK_ClientRelationships_Parent FOREIGN KEY REFERENCES dbo.Clients(ClientId),
        RelationshipType nvarchar(40) NOT NULL,
        IsLegalRepresentative bit NOT NULL CONSTRAINT DF_ClientRelationships_Legal DEFAULT(0),
        CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_ClientRelationships_Created DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT UQ_ClientRelationships_Pair UNIQUE(ChildClientId,ParentClientId),
        CONSTRAINT CK_ClientRelationships_Self CHECK (ChildClientId<>ParentClientId),
        CONSTRAINT CK_ClientRelationships_Type CHECK (RelationshipType IN (N'Mother',N'Father',N'Guardian',N'OtherRepresentative',N'Мать',N'Отец',N'Опекун',N'Другой представитель'))
    );
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ClientRelationships') AND name=N'IX_ClientRelationships_Parent')
    EXEC(N'CREATE INDEX IX_ClientRelationships_Parent ON dbo.ClientRelationships(ParentClientId,ChildClientId)');

IF OBJECT_ID(N'dbo.ClientProducts',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ClientProducts (
        ClientProductId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ClientProducts PRIMARY KEY,
        ClientId int NOT NULL CONSTRAINT FK_ClientProducts_Client FOREIGN KEY REFERENCES dbo.Clients(ClientId),
        ComponentId int NOT NULL CONSTRAINT FK_ClientProducts_Component FOREIGN KEY REFERENCES dbo.Components(Id),
        StartDate date NOT NULL,
        EndDate date NULL,
        Status nvarchar(24) NOT NULL CONSTRAINT DF_ClientProducts_Status DEFAULT(N'Active'),
        ServiceStatus nvarchar(32) NULL,
        CreatedByUserId int NULL CONSTRAINT FK_ClientProducts_User FOREIGN KEY REFERENCES dbo.Users(Id),
        CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_ClientProducts_Created DEFAULT(SYSUTCDATETIME()),
        UpdatedAt datetime2(7) NOT NULL CONSTRAINT DF_ClientProducts_Updated DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT CK_ClientProducts_Dates CHECK (StartDate>='19000101' AND (EndDate IS NULL OR (EndDate>='19000101' AND EndDate>=StartDate))),
        CONSTRAINT CK_ClientProducts_Status CHECK (Status IN (N'Active',N'Suspended',N'Completed',N'Активен',N'Приостановлен',N'Приостановлена',N'Приостановлено',N'Завершён',N'Завершен',N'Завершена',N'Завершено')),
        CONSTRAINT CK_ClientProducts_ServiceStatus CHECK (ServiceStatus IS NULL OR ServiceStatus IN (N'Available',N'Assigned',N'Issued',N'Prepared',N'Open',N'Active',N'Closed',N'Suspended',N'Blocked',N'Expired',N'Completed',N'Canceled',N'Доступен',N'Назначен',N'Выдан',N'Подготовлен',N'Подготовлена',N'Подготовлено',N'Открыт',N'Активен',N'Активна',N'Действует',N'Закрыт',N'Закрыта',N'Приостановлен',N'Заблокирована',N'Истекла',N'Завершён',N'Завершено',N'Отменено'))
    );
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ClientProducts') AND name=N'IX_ClientProducts_ClientStatus')
    EXEC(N'CREATE INDEX IX_ClientProducts_ClientStatus ON dbo.ClientProducts(ClientId,Status,StartDate) INCLUDE(ComponentId,EndDate)');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ClientProducts') AND name=N'IX_ClientProducts_Component')
    EXEC(N'CREATE INDEX IX_ClientProducts_Component ON dbo.ClientProducts(ComponentId,ClientId,Status)');

IF OBJECT_ID(N'dbo.DepositDetails',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DepositDetails (
        DepositDetailId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_DepositDetails PRIMARY KEY,
        ClientProductId int NOT NULL CONSTRAINT FK_DepositDetails_Product FOREIGN KEY REFERENCES dbo.ClientProducts(ClientProductId) ON DELETE CASCADE,
        DepositName nvarchar(200) NOT NULL,
        Currency nvarchar(3) NOT NULL,
        InitialAmount decimal(18,2) NOT NULL,
        InterestRate decimal(9,4) NOT NULL,
        TermMonths int NOT NULL,
        ReplenishmentAllowed bit NOT NULL CONSTRAINT DF_DepositDetails_Replenishment DEFAULT(0),
        CapitalizationPeriod nvarchar(32) NOT NULL,
        RepresentativeClientId int NULL CONSTRAINT FK_DepositDetails_Representative FOREIGN KEY REFERENCES dbo.Clients(ClientId),
        OpenedByUserId int NULL CONSTRAINT FK_DepositDetails_User FOREIGN KEY REFERENCES dbo.Users(Id),
        CONSTRAINT UQ_DepositDetails_Product UNIQUE(ClientProductId),
        CONSTRAINT CK_DepositDetails_Amount CHECK (InitialAmount>=0 AND InterestRate>=0 AND InterestRate<=100),
        CONSTRAINT CK_DepositDetails_Term CHECK (TermMonths BETWEEN 1 AND 1200),
        CONSTRAINT CK_DepositDetails_Currency CHECK (Currency IN (N'BYN',N'RUB')),
        CONSTRAINT CK_DepositDetails_Capitalization CHECK (CapitalizationPeriod IN (N'Monthly',N'Quarterly',N'Annually',N'None',N'AtMaturity',N'Ежемесячно',N'Ежеквартально',N'Ежегодно',N'Без капитализации',N'В конце срока'))
    );
END;

IF OBJECT_ID(N'dbo.CardDetails',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CardDetails (
        CardDetailId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_CardDetails PRIMARY KEY,
        ClientProductId int NOT NULL CONSTRAINT FK_CardDetails_Product FOREIGN KEY REFERENCES dbo.ClientProducts(ClientProductId) ON DELETE CASCADE,
        CardType nvarchar(32) NOT NULL,
        PaymentSystem nvarchar(50) NOT NULL,
        CardholderClientId int NOT NULL CONSTRAINT FK_CardDetails_Holder FOREIGN KEY REFERENCES dbo.Clients(ClientId),
        RelatedChildClientId int NOT NULL CONSTRAINT FK_CardDetails_Child FOREIGN KEY REFERENCES dbo.Clients(ClientId),
        RelatedParentClientId int NULL CONSTRAINT FK_CardDetails_Parent FOREIGN KEY REFERENCES dbo.Clients(ClientId),
        ExpirationDate date NOT NULL,
        TermMonths int NULL,
        CONSTRAINT UQ_CardDetails_Product UNIQUE(ClientProductId),
        CONSTRAINT CK_CardDetails_Type CHECK (CardType IN (N'Representative',N'ChildAdditional',N'ChildMain',N'Карточка представителя',N'Дополнительная детская',N'Основная детская')),
        CONSTRAINT CK_CardDetails_Term CHECK (TermMonths IS NULL OR TermMonths BETWEEN 1 AND 1200),
        CONSTRAINT CK_CardDetails_Date CHECK (ExpirationDate>='19000101'),
        CONSTRAINT CK_CardDetails_Payment CHECK (LEN(LTRIM(RTRIM(PaymentSystem)))>0)
    );
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.CardDetails') AND name=N'IX_CardDetails_Child')
    EXEC(N'CREATE INDEX IX_CardDetails_Child ON dbo.CardDetails(RelatedChildClientId,CardType)');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.CardDetails') AND name=N'IX_CardDetails_Parent')
    EXEC(N'CREATE INDEX IX_CardDetails_Parent ON dbo.CardDetails(RelatedParentClientId,CardType)');

IF OBJECT_ID(N'dbo.InsuranceDetails',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.InsuranceDetails (
        InsuranceDetailId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_InsuranceDetails PRIMARY KEY,
        ClientProductId int NOT NULL CONSTRAINT FK_InsuranceDetails_Product FOREIGN KEY REFERENCES dbo.ClientProducts(ClientProductId) ON DELETE CASCADE,
        InsuranceProgram nvarchar(200) NOT NULL,
        RepresentativeClientId int NOT NULL CONSTRAINT FK_InsuranceDetails_Representative FOREIGN KEY REFERENCES dbo.Clients(ClientId),
        CoverageAmount decimal(18,2) NOT NULL,
        InsurancePremium decimal(18,2) NOT NULL,
        StartDate date NOT NULL,
        EndDate date NOT NULL,
        CONSTRAINT UQ_InsuranceDetails_Product UNIQUE(ClientProductId),
        CONSTRAINT CK_InsuranceDetails_Dates CHECK (StartDate>='19000101' AND EndDate>=StartDate),
        CONSTRAINT CK_InsuranceDetails_Amount CHECK (CoverageAmount>0 AND InsurancePremium>=0)
    );
END;

/* Метаданные услуги не дублируют Components: название, тип и доступность остаются в Components. */
IF OBJECT_ID(N'dbo.ComponentServiceSettings',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ComponentServiceSettings (
        ComponentId int NOT NULL CONSTRAINT PK_ComponentServiceSettings PRIMARY KEY CONSTRAINT FK_ComponentServiceSettings_Component FOREIGN KEY REFERENCES dbo.Components(Id) ON DELETE CASCADE,
        ServiceCategory nvarchar(32) NOT NULL CONSTRAINT DF_ComponentServiceSettings_Category DEFAULT(N'Other'),
        ServiceCode nvarchar(64) NULL,
        Conditions nvarchar(2000) NOT NULL CONSTRAINT DF_ComponentServiceSettings_Conditions DEFAULT(N''),
        SettingsJson nvarchar(max) NOT NULL CONSTRAINT DF_ComponentServiceSettings_Json DEFAULT(N'{}'),
        UpdatedAt datetime2(7) NOT NULL CONSTRAINT DF_ComponentServiceSettings_Updated DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT CK_ComponentServiceSettings_Category CHECK (ServiceCategory IN (N'Other',N'Deposit',N'Card',N'Insurance',N'Gift')),
        CONSTRAINT CK_ComponentServiceSettings_Json CHECK (ISJSON(SettingsJson)=1)
    );
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ComponentServiceSettings') AND name=N'UQ_ComponentServiceSettings_Code')
    EXEC(N'CREATE UNIQUE INDEX UQ_ComponentServiceSettings_Code ON dbo.ComponentServiceSettings(ServiceCode) WHERE ServiceCode IS NOT NULL');

IF OBJECT_ID(N'dbo.GiftCatalog',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GiftCatalog (
        GiftId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_GiftCatalog PRIMARY KEY,
        Name nvarchar(200) NOT NULL CONSTRAINT UQ_GiftCatalog_Name UNIQUE,
        AgeCategory nvarchar(100) NOT NULL CONSTRAINT DF_GiftCatalog_AgeCategory DEFAULT(N''),
        MinAge int NOT NULL CONSTRAINT DF_GiftCatalog_MinAge DEFAULT(0),
        MaxAge int NOT NULL CONSTRAINT DF_GiftCatalog_MaxAge DEFAULT(17),
        IsActive bit NOT NULL CONSTRAINT DF_GiftCatalog_Active DEFAULT(1),
        CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_GiftCatalog_Created DEFAULT(SYSUTCDATETIME()),
        UpdatedAt datetime2(7) NOT NULL CONSTRAINT DF_GiftCatalog_Updated DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT CK_GiftCatalog_Name CHECK (LEN(LTRIM(RTRIM(Name)))>0),
        CONSTRAINT CK_GiftCatalog_Age CHECK (MinAge>=0 AND MaxAge>=MinAge AND MaxAge<=120),
        CONSTRAINT CK_GiftCatalog_Category CHECK (LEN(LTRIM(RTRIM(AgeCategory)))>0)
    );
END;

IF OBJECT_ID(N'dbo.GiftIssuances',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GiftIssuances (
        GiftIssuanceId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_GiftIssuances PRIMARY KEY,
        ClientId int NOT NULL CONSTRAINT FK_GiftIssuances_Client FOREIGN KEY REFERENCES dbo.Clients(ClientId),
        ClientProductId int NOT NULL CONSTRAINT FK_GiftIssuances_Product FOREIGN KEY REFERENCES dbo.ClientProducts(ClientProductId) ON DELETE CASCADE,
        GiftId int NOT NULL CONSTRAINT FK_GiftIssuances_Gift FOREIGN KEY REFERENCES dbo.GiftCatalog(GiftId),
        GiftName nvarchar(200) NOT NULL,
        AgeCategory nvarchar(100) NOT NULL CONSTRAINT DF_GiftIssuances_AgeCategory DEFAULT(N''),
        GiftDate date NULL,
        IssuedByUserId int NULL CONSTRAINT FK_GiftIssuances_User FOREIGN KEY REFERENCES dbo.Users(Id),
        Status nvarchar(24) NOT NULL CONSTRAINT DF_GiftIssuances_Status DEFAULT(N'Assigned'),
        CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_GiftIssuances_Created DEFAULT(SYSUTCDATETIME()),
        UpdatedAt datetime2(7) NOT NULL CONSTRAINT DF_GiftIssuances_Updated DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT UQ_GiftIssuances_Product UNIQUE(ClientProductId),
        CONSTRAINT CK_GiftIssuances_Status CHECK (Status IN (N'Available',N'Assigned',N'Issued',N'Доступен',N'Назначен',N'Выдан')),
        CONSTRAINT CK_GiftIssuances_Issued CHECK ((Status IN (N'Issued',N'Выдан') AND GiftDate IS NOT NULL AND IssuedByUserId IS NOT NULL) OR (Status NOT IN (N'Issued',N'Выдан') AND GiftDate IS NULL AND IssuedByUserId IS NULL)),
        CONSTRAINT CK_GiftIssuances_Date CHECK (GiftDate IS NULL OR GiftDate>='19000101'),
        CONSTRAINT CK_GiftIssuances_Category CHECK (LEN(LTRIM(RTRIM(AgeCategory)))>0)
    );
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.GiftIssuances') AND name=N'IX_GiftIssuances_Client')
    EXEC(N'CREATE INDEX IX_GiftIssuances_Client ON dbo.GiftIssuances(ClientId,Status,GiftDate)');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.GiftIssuances') AND name=N'IX_GiftIssuances_Gift')
    EXEC(N'CREATE INDEX IX_GiftIssuances_Gift ON dbo.GiftIssuances(GiftId,Status)');

COMMIT TRANSACTION;
GO

/* Дополнительная защита типов на уровне SQL; API также проверяет их в транзакции. */
IF OBJECT_ID(N'dbo.TR_ClientRelationships_Types',N'TR') IS NULL
    EXEC(N'CREATE TRIGGER dbo.TR_ClientRelationships_Types ON dbo.ClientRelationships AFTER INSERT,UPDATE AS BEGIN SET NOCOUNT ON; IF EXISTS (SELECT 1 FROM inserted r JOIN dbo.Clients c ON c.ClientId=r.ChildClientId JOIN dbo.Clients p ON p.ClientId=r.ParentClientId WHERE c.ClientType NOT IN (N''Child'',N''Ребёнок'') OR p.ClientType NOT IN (N''Parent'',N''Родитель'') OR r.ChildClientId=r.ParentClientId) BEGIN ;THROW 51001, N''Связь допускается только между ребёнком и родителем; клиент не может быть связан с самим собой.'', 1; END; END;');
GO
IF OBJECT_ID(N'dbo.TR_Clients_TypeChange',N'TR') IS NULL
    EXEC(N'CREATE TRIGGER dbo.TR_Clients_TypeChange ON dbo.Clients AFTER UPDATE AS BEGIN SET NOCOUNT ON; IF EXISTS (SELECT 1 FROM inserted i JOIN deleted d ON d.ClientId=i.ClientId WHERE i.ClientType<>d.ClientType AND EXISTS (SELECT 1 FROM dbo.ClientRelationships r WHERE r.ChildClientId=i.ClientId OR r.ParentClientId=i.ClientId)) BEGIN ;THROW 51002, N''Нельзя изменить тип клиента, у которого есть связи.'', 1; END; END;');
GO
IF OBJECT_ID(N'dbo.TR_Clients_BirthDate',N'TR') IS NULL
    EXEC(N'CREATE TRIGGER dbo.TR_Clients_BirthDate ON dbo.Clients AFTER INSERT,UPDATE AS BEGIN SET NOCOUNT ON; IF EXISTS (SELECT 1 FROM inserted WHERE BirthDate>CONVERT(date,SYSUTCDATETIME())) BEGIN ;THROW 51003, N''Дата рождения не может быть в будущем.'', 1; END; END;');
GO
IF OBJECT_ID(N'dbo.TR_GiftIssuances_Date',N'TR') IS NULL
    EXEC(N'CREATE TRIGGER dbo.TR_GiftIssuances_Date ON dbo.GiftIssuances AFTER INSERT,UPDATE AS BEGIN SET NOCOUNT ON; IF EXISTS (SELECT 1 FROM inserted WHERE GiftDate>CONVERT(date,SYSUTCDATETIME())) BEGIN ;THROW 51004, N''Дата выдачи подарка не может быть в будущем.'', 1; END; END;');
GO

BEGIN TRANSACTION;
DECLARE @Product int=(SELECT Id FROM dbo.Products WHERE Name=N'Детский');
IF @Product IS NULL PRINT N'Продукт «Детский» не найден: выполните database/02_SeedData.sql, затем повторите этот скрипт.';
IF @Product IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.Components WHERE ProductId=@Product AND Name=N'Накопительный вклад «Растём вместе»') INSERT dbo.Components(ProductId,Name,Type,Description,Status) VALUES(@Product,N'Накопительный вклад «Растём вместе»',N'Account',N'Учебный вклад на имя ребёнка в белорусских рублях.',N'Active');
    IF NOT EXISTS (SELECT 1 FROM dbo.Components WHERE ProductId=@Product AND Name=N'Накопительный вклад «На будущее»') INSERT dbo.Components(ProductId,Name,Type,Description,Status) VALUES(@Product,N'Накопительный вклад «На будущее»',N'Account',N'Учебный вклад на имя ребёнка в российских рублях.',N'Active');
    IF NOT EXISTS (SELECT 1 FROM dbo.Components WHERE ProductId=@Product AND Name=N'Платёжная карточка законного представителя') INSERT dbo.Components(ProductId,Name,Type,Description,Status) VALUES(@Product,N'Платёжная карточка законного представителя',N'Card',N'Учебная карточка законного представителя, связанная с ребёнком.',N'Active');
    IF NOT EXISTS (SELECT 1 FROM dbo.Components WHERE ProductId=@Product AND Name=N'Дополнительная детская платёжная карточка') INSERT dbo.Components(ProductId,Name,Type,Description,Status) VALUES(@Product,N'Дополнительная детская платёжная карточка',N'Card',N'Дополнительная карточка ребёнка к счёту представителя; без платёжных реквизитов.',N'Active');
    IF NOT EXISTS (SELECT 1 FROM dbo.Components WHERE ProductId=@Product AND Name=N'Основная детская платёжная карточка') INSERT dbo.Components(ProductId,Name,Type,Description,Status) VALUES(@Product,N'Основная детская платёжная карточка',N'Card',N'Основная учебная карточка ребёнка; возрастные правила настраиваются.',N'Active');
    IF NOT EXISTS (SELECT 1 FROM dbo.Components WHERE ProductId=@Product AND Name=N'Страхование «С заботой о детях»') INSERT dbo.Components(ProductId,Name,Type,Description,Status) VALUES(@Product,N'Страхование «С заботой о детях»',N'Service',N'Учёт добровольного страхования ребёнка от несчастных случаев.',N'Active');
    IF NOT EXISTS (SELECT 1 FROM dbo.Components WHERE ProductId=@Product AND Name=N'Программа подарков для юных клиентов') INSERT dbo.Components(ProductId,Name,Type,Description,Status) VALUES(@Product,N'Программа подарков для юных клиентов',N'Service',N'Дополнительная программа лояльности; не является обязательной банковской услугой.',N'Active');

    DECLARE @Components TABLE (Name nvarchar(200),Category nvarchar(32),Code nvarchar(64),Conditions nvarchar(2000),Settings nvarchar(max));
    INSERT @Components VALUES
    (N'Накопительный вклад «Растём вместе»',N'Deposit',N'DepositGrow',N'Учебный вклад в BYN. Сумма, ставка и срок редактируются; реальные операции не выполняются.',N'{"currency":"BYN","defaultTermMonths":60,"minAmount":0,"defaultInterestRate":0,"replenishmentAllowed":true,"capitalizationPeriod":"Monthly"}'),
    (N'Накопительный вклад «На будущее»',N'Deposit',N'DepositFuture',N'Учебный вклад в RUB. Сумма, ставка и срок редактируются; реальные операции не выполняются.',N'{"currency":"RUB","defaultTermMonths":60,"minAmount":0,"defaultInterestRate":0,"replenishmentAllowed":true,"capitalizationPeriod":"Monthly"}'),
    (N'Платёжная карточка законного представителя',N'Card',N'CardRepresentative',N'Карточка представителя, связанная с ребёнком; возрастные правила настраиваются.',N'{"cardType":"Representative","minAge":0,"maxAge":17,"defaultTermMonths":60}'),
    (N'Дополнительная детская платёжная карточка',N'Card',N'CardChildAdditional',N'Дополнительная карточка ребёнка; возрастные правила настраиваются.',N'{"cardType":"ChildAdditional","minAge":6,"maxAge":18,"defaultTermMonths":35}'),
    (N'Основная детская платёжная карточка',N'Card',N'CardChildMain',N'Основная карточка ребёнка; возрастные правила настраиваются.',N'{"cardType":"ChildMain","minAge":14,"maxAge":18,"defaultTermMonths":60}'),
    (N'Страхование «С заботой о детях»',N'Insurance',N'InsuranceChild',N'Учебное добровольное страхование; варианты защиты и стоимость редактируются.',N'{"defaultTermMonths":12,"minAge":0,"maxAge":17,"insuranceOptions":[{"coverageAmount":3000,"premium":0},{"coverageAmount":5000,"premium":0}]}'),
    (N'Программа подарков для юных клиентов',N'Gift',N'GiftProgram',N'Дополнительная программа лояльности; подарок не является обязательной банковской услугой.',N'{}');
    INSERT dbo.ComponentServiceSettings(ComponentId,ServiceCategory,ServiceCode,Conditions,SettingsJson)
    SELECT c.Id,s.Category,s.Code,s.Conditions,s.Settings FROM @Components s JOIN dbo.Components c ON c.ProductId=@Product AND c.Name=s.Name
    WHERE NOT EXISTS (SELECT 1 FROM dbo.ComponentServiceSettings x WHERE x.ComponentId=c.Id);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.GiftCatalog WHERE Name=N'Копилка') INSERT dbo.GiftCatalog(Name,AgeCategory,MinAge,MaxAge) VALUES(N'Копилка',N'4–10 лет',4,10);
IF NOT EXISTS (SELECT 1 FROM dbo.GiftCatalog WHERE Name=N'Ростомер') INSERT dbo.GiftCatalog(Name,AgeCategory,MinAge,MaxAge) VALUES(N'Ростомер',N'0–6 лет',0,6);
IF NOT EXISTS (SELECT 1 FROM dbo.GiftCatalog WHERE Name=N'Портативное зарядное устройство') INSERT dbo.GiftCatalog(Name,AgeCategory,MinAge,MaxAge) VALUES(N'Портативное зарядное устройство',N'11–17 лет',11,17);
IF NOT EXISTS (SELECT 1 FROM dbo.GiftCatalog WHERE Name=N'Учебный набор') INSERT dbo.GiftCatalog(Name,AgeCategory,MinAge,MaxAge) VALUES(N'Учебный набор',N'6–17 лет',6,17);

/* Вымышленные данные по умолчанию: клиенты, связи, все категории услуг и история.
   Установите 0 только для установки схемы без этих записей; таблицы и настройки не меняются.
   Ключи фикстур — имя/тип клиента, пара связи, клиент/компонент/дата подключения.
   Существующие строки не обновляются (кроме первого перевода Нины в неактивный статус). */
DECLARE @SeedDemoClients bit=1;
DECLARE @DemoActor int=COALESCE((SELECT Id FROM dbo.Users WHERE Login=N'manager'),(SELECT MIN(Id) FROM dbo.Users WHERE IsActive=1),(SELECT MIN(Id) FROM dbo.Users));
IF @SeedDemoClients=1 AND @Product IS NOT NULL AND @DemoActor IS NULL
    PRINT N'Вымышленные клиенты не добавлены: нет сотрудника для истории. Выполните database/02_SeedData.sql и повторите скрипт.';
IF @SeedDemoClients=1 AND @Product IS NOT NULL AND @DemoActor IS NOT NULL
BEGIN
    DECLARE @DemoClients TABLE (LastName nvarchar(100),FirstName nvarchar(100),BirthDate date,ClientType nvarchar(24),PRIMARY KEY(LastName,FirstName,ClientType));
    INSERT @DemoClients(LastName,FirstName,BirthDate,ClientType) VALUES
        (N'ДемоРебёнок',N'Алекс','20140510',N'Child'),
        (N'ДемоРебёнок',N'Ольга','20100821',N'Child'),
        (N'ДемоРебёнок',N'Егор','20200214',N'Child'),
        (N'ДемоРебёнок',N'Нина','20171103',N'Child'),
        (N'ДемоРодитель',N'Мария','19850915',N'Parent'),
        (N'ДемоРодитель',N'Иван','19820320',N'Parent'),
        (N'ДемоРодитель',N'Анна','19880612',N'Parent'),
        (N'ДемоРодитель',N'Павел','19790418',N'Parent');
    DECLARE @InsertedDemoClients TABLE (ClientId int PRIMARY KEY);
    INSERT dbo.Clients(LastName,FirstName,BirthDate,ClientType,Phone,Status)
    OUTPUT inserted.ClientId INTO @InsertedDemoClients(ClientId)
    SELECT d.LastName,d.FirstName,d.BirthDate,d.ClientType,NULL,N'Active'
    FROM @DemoClients d
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Clients c WHERE c.LastName=d.LastName AND c.FirstName=d.FirstName AND c.ClientType=d.ClientType);

    DECLARE @Alex int=(SELECT MIN(ClientId) FROM dbo.Clients WHERE LastName=N'ДемоРебёнок' AND FirstName=N'Алекс' AND ClientType=N'Child');
    DECLARE @Olga int=(SELECT MIN(ClientId) FROM dbo.Clients WHERE LastName=N'ДемоРебёнок' AND FirstName=N'Ольга' AND ClientType=N'Child');
    DECLARE @Egor int=(SELECT MIN(ClientId) FROM dbo.Clients WHERE LastName=N'ДемоРебёнок' AND FirstName=N'Егор' AND ClientType=N'Child');
    DECLARE @Nina int=(SELECT MIN(ClientId) FROM dbo.Clients WHERE LastName=N'ДемоРебёнок' AND FirstName=N'Нина' AND ClientType=N'Child');
    DECLARE @Maria int=(SELECT MIN(ClientId) FROM dbo.Clients WHERE LastName=N'ДемоРодитель' AND FirstName=N'Мария' AND ClientType=N'Parent');
    DECLARE @Ivan int=(SELECT MIN(ClientId) FROM dbo.Clients WHERE LastName=N'ДемоРодитель' AND FirstName=N'Иван' AND ClientType=N'Parent');
    DECLARE @Anna int=(SELECT MIN(ClientId) FROM dbo.Clients WHERE LastName=N'ДемоРодитель' AND FirstName=N'Анна' AND ClientType=N'Parent');
    DECLARE @Pavel int=(SELECT MIN(ClientId) FROM dbo.Clients WHERE LastName=N'ДемоРодитель' AND FirstName=N'Павел' AND ClientType=N'Parent');

    DECLARE @DemoRelationships TABLE (ChildClientId int,ParentClientId int,RelationshipType nvarchar(40),IsLegalRepresentative bit,PRIMARY KEY(ChildClientId,ParentClientId));
    INSERT @DemoRelationships(ChildClientId,ParentClientId,RelationshipType,IsLegalRepresentative) VALUES
        (@Alex,@Maria,N'Mother',1),(@Alex,@Ivan,N'Father',1),(@Olga,@Anna,N'Mother',1),
        (@Egor,@Anna,N'Mother',1),(@Nina,@Pavel,N'Guardian',1),(@Egor,@Pavel,N'OtherRepresentative',0);
    INSERT dbo.ClientRelationships(ChildClientId,ParentClientId,RelationshipType,IsLegalRepresentative)
    SELECT d.ChildClientId,d.ParentClientId,d.RelationshipType,d.IsLegalRepresentative FROM @DemoRelationships d
    WHERE NOT EXISTS (SELECT 1 FROM dbo.ClientRelationships r WHERE r.ChildClientId=d.ChildClientId AND r.ParentClientId=d.ParentClientId)
      AND EXISTS (SELECT 1 FROM dbo.Clients c WHERE c.ClientId=d.ChildClientId AND c.Status IN (N'Active',N'Активный'))
      AND EXISTS (SELECT 1 FROM dbo.Clients c WHERE c.ClientId=d.ParentClientId AND c.Status IN (N'Active',N'Активный'));

    DECLARE @Grow int=(SELECT Id FROM dbo.Components WHERE ProductId=@Product AND Name=N'Накопительный вклад «Растём вместе»');
    DECLARE @Future int=(SELECT Id FROM dbo.Components WHERE ProductId=@Product AND Name=N'Накопительный вклад «На будущее»');
    DECLARE @RepresentativeCard int=(SELECT Id FROM dbo.Components WHERE ProductId=@Product AND Name=N'Платёжная карточка законного представителя');
    DECLARE @AdditionalCard int=(SELECT Id FROM dbo.Components WHERE ProductId=@Product AND Name=N'Дополнительная детская платёжная карточка');
    DECLARE @MainCard int=(SELECT Id FROM dbo.Components WHERE ProductId=@Product AND Name=N'Основная детская платёжная карточка');
    DECLARE @Insurance int=(SELECT Id FROM dbo.Components WHERE ProductId=@Product AND Name=N'Страхование «С заботой о детях»');
    DECLARE @GiftComponent int=(SELECT Id FROM dbo.Components WHERE ProductId=@Product AND Name=N'Программа подарков для юных клиентов');
    DECLARE @Control int=(SELECT Id FROM dbo.Components WHERE ProductId=@Product AND Name=N'Родительский контроль');
    DECLARE @DemoProducts TABLE (FixtureKey nvarchar(40) PRIMARY KEY,ClientId int,ComponentId int,StartDate date,EndDate date,Status nvarchar(24),ServiceStatus nvarchar(32),ClientProductId int NULL);
    INSERT @DemoProducts(FixtureKey,ClientId,ComponentId,StartDate,EndDate,Status,ServiceStatus) VALUES
        (N'GrowAlex',@Alex,@Grow,'20261001','20271001',N'Active',N'Open'),
        (N'FutureAlex',@Alex,@Future,'20261015','20271015',N'Active',N'Prepared'),
        (N'GrowOlga',@Olga,@Grow,'20250110','20260110',N'Completed',N'Closed'),
        (N'CardMaria',@Maria,@RepresentativeCard,'20260901','20310901',N'Active',N'Active'),
        (N'CardAlex',@Alex,@AdditionalCard,'20260901','20290801',N'Active',N'Active'),
        (N'CardOlga',@Olga,@MainCard,'20261101','20311101',N'Active',N'Active'),
        (N'InsuranceAlex',@Alex,@Insurance,'20261201','20271201',N'Active',N'Active'),
        (N'InsuranceNina',@Nina,@Insurance,'20250301','20260301',N'Completed',N'Completed'),
        (N'GiftEgor',@Egor,@GiftComponent,'20261210',NULL,N'Active',N'Assigned'),
        (N'GiftAlex',@Alex,@GiftComponent,'20261115','20261115',N'Completed',N'Issued'),
        (N'GiftNina',@Nina,@GiftComponent,'20230515','20230515',N'Completed',N'Issued'),
        (N'GiftOlga',@Olga,@GiftComponent,'20261020',NULL,N'Active',N'Available'),
        (N'ControlAlex',@Alex,@Control,'20260905',NULL,N'Suspended',N'Suspended');
    INSERT dbo.ClientProducts(ClientId,ComponentId,StartDate,EndDate,Status,ServiceStatus,CreatedByUserId,CreatedAt,UpdatedAt)
    SELECT d.ClientId,d.ComponentId,d.StartDate,d.EndDate,d.Status,d.ServiceStatus,@DemoActor,CAST(d.StartDate AS datetime2(7)),CAST(d.StartDate AS datetime2(7))
    FROM @DemoProducts d
    WHERE d.ComponentId IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.Clients c WHERE c.ClientId=d.ClientId AND c.Status IN (N'Active',N'Активный'))
      AND NOT EXISTS (SELECT 1 FROM dbo.ClientProducts cp WHERE cp.ClientId=d.ClientId AND cp.ComponentId=d.ComponentId AND cp.StartDate=d.StartDate);
    UPDATE d SET ClientProductId=(SELECT MIN(cp.ClientProductId) FROM dbo.ClientProducts cp WHERE cp.ClientId=d.ClientId AND cp.ComponentId=d.ComponentId AND cp.StartDate=d.StartDate) FROM @DemoProducts d;

    DECLARE @DemoDeposits TABLE (FixtureKey nvarchar(40) PRIMARY KEY,DepositName nvarchar(200),Currency nvarchar(3),InitialAmount decimal(18,2),InterestRate decimal(9,4),TermMonths int,ReplenishmentAllowed bit,CapitalizationPeriod nvarchar(32),RepresentativeClientId int NULL,OpenedByUserId int NULL);
    INSERT @DemoDeposits(FixtureKey,DepositName,Currency,InitialAmount,InterestRate,TermMonths,ReplenishmentAllowed,CapitalizationPeriod,RepresentativeClientId,OpenedByUserId) VALUES
        (N'GrowAlex',N'Растём вместе',N'BYN',250.00,2.5000,12,1,N'Monthly',@Maria,@DemoActor),
        (N'FutureAlex',N'На будущее',N'RUB',7000.00,3.2500,12,0,N'AtMaturity',@Ivan,NULL),
        (N'GrowOlga',N'Растём вместе',N'BYN',500.00,2.7500,12,1,N'Quarterly',@Anna,@DemoActor);
    INSERT dbo.DepositDetails(ClientProductId,DepositName,Currency,InitialAmount,InterestRate,TermMonths,ReplenishmentAllowed,CapitalizationPeriod,RepresentativeClientId,OpenedByUserId)
    SELECT p.ClientProductId,d.DepositName,d.Currency,d.InitialAmount,d.InterestRate,d.TermMonths,d.ReplenishmentAllowed,d.CapitalizationPeriod,d.RepresentativeClientId,d.OpenedByUserId
    FROM @DemoDeposits d JOIN @DemoProducts p ON p.FixtureKey=d.FixtureKey
    WHERE p.ClientProductId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.DepositDetails x WHERE x.ClientProductId=p.ClientProductId);

    DECLARE @DemoCards TABLE (FixtureKey nvarchar(40) PRIMARY KEY,CardType nvarchar(32),PaymentSystem nvarchar(50),CardholderClientId int,RelatedChildClientId int,RelatedParentClientId int,ExpirationDate date,TermMonths int);
    INSERT @DemoCards(FixtureKey,CardType,PaymentSystem,CardholderClientId,RelatedChildClientId,RelatedParentClientId,ExpirationDate,TermMonths) VALUES
        (N'CardMaria',N'Representative',N'Mastercard',@Maria,@Alex,@Maria,'20310901',60),
        (N'CardAlex',N'ChildAdditional',N'Белкарт',@Alex,@Alex,@Maria,'20290801',35),
        (N'CardOlga',N'ChildMain',N'Visa',@Olga,@Olga,@Anna,'20311101',60);
    INSERT dbo.CardDetails(ClientProductId,CardType,PaymentSystem,CardholderClientId,RelatedChildClientId,RelatedParentClientId,ExpirationDate,TermMonths)
    SELECT p.ClientProductId,d.CardType,d.PaymentSystem,d.CardholderClientId,d.RelatedChildClientId,d.RelatedParentClientId,d.ExpirationDate,d.TermMonths
    FROM @DemoCards d JOIN @DemoProducts p ON p.FixtureKey=d.FixtureKey
    WHERE p.ClientProductId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.CardDetails x WHERE x.ClientProductId=p.ClientProductId);

    DECLARE @DemoInsurance TABLE (FixtureKey nvarchar(40) PRIMARY KEY,RepresentativeClientId int,CoverageAmount decimal(18,2),InsurancePremium decimal(18,2));
    INSERT @DemoInsurance(FixtureKey,RepresentativeClientId,CoverageAmount,InsurancePremium) VALUES
        (N'InsuranceAlex',@Maria,5000.00,67.00),(N'InsuranceNina',@Pavel,3000.00,0.00);
    INSERT dbo.InsuranceDetails(ClientProductId,InsuranceProgram,RepresentativeClientId,CoverageAmount,InsurancePremium,StartDate,EndDate)
    SELECT p.ClientProductId,N'С заботой о детях',d.RepresentativeClientId,d.CoverageAmount,d.InsurancePremium,p.StartDate,p.EndDate
    FROM @DemoInsurance d JOIN @DemoProducts p ON p.FixtureKey=d.FixtureKey
    WHERE p.ClientProductId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.InsuranceDetails x WHERE x.ClientProductId=p.ClientProductId);

    DECLARE @DemoGifts TABLE (FixtureKey nvarchar(40) PRIMARY KEY,GiftName nvarchar(200),GiftDate date NULL);
    INSERT @DemoGifts(FixtureKey,GiftName,GiftDate) VALUES
        (N'GiftEgor',N'Копилка',NULL),(N'GiftAlex',N'Учебный набор','20261115'),
        (N'GiftNina',N'Ростомер','20230515'),(N'GiftOlga',N'Портативное зарядное устройство',NULL);
    INSERT dbo.GiftIssuances(ClientId,ClientProductId,GiftId,GiftName,AgeCategory,GiftDate,IssuedByUserId,Status,CreatedAt,UpdatedAt)
    SELECT p.ClientId,p.ClientProductId,g.GiftId,g.Name,g.AgeCategory,d.GiftDate,CASE WHEN p.ServiceStatus=N'Issued' THEN @DemoActor ELSE NULL END,p.ServiceStatus,CAST(p.StartDate AS datetime2(7)),CAST(COALESCE(d.GiftDate,p.StartDate) AS datetime2(7))
    FROM @DemoGifts d JOIN @DemoProducts p ON p.FixtureKey=d.FixtureKey JOIN dbo.GiftCatalog g ON g.Name=d.GiftName
    WHERE p.ClientProductId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.GiftIssuances x WHERE x.ClientProductId=p.ClientProductId);

    /* Примеры истории: события видны в карточке услуги и в административном журнале. */
    INSERT dbo.AuditLogs(UserId,Action,Entity,EntityId,Details,CreatedAt)
    SELECT @DemoActor,N'ClientCreated',N'Clients',CONVERT(nvarchar(80),c.ClientId),CONCAT(N'{"clientType":"',c.ClientType,N'","status":"Active"}'),CAST(N'20230101' AS datetime2(7))
    FROM dbo.Clients c JOIN @DemoClients d ON c.LastName=d.LastName AND c.FirstName=d.FirstName AND c.ClientType=d.ClientType
    WHERE c.ClientId IN (SELECT MIN(x.ClientId) FROM dbo.Clients x JOIN @DemoClients y ON x.LastName=y.LastName AND x.FirstName=y.FirstName AND x.ClientType=y.ClientType GROUP BY y.LastName,y.FirstName,y.ClientType)
      AND NOT EXISTS (SELECT 1 FROM dbo.AuditLogs a WHERE a.Entity=N'Clients' AND a.EntityId=CONVERT(nvarchar(80),c.ClientId) AND a.Action=N'ClientCreated');
    INSERT dbo.AuditLogs(UserId,Action,Entity,EntityId,Details,CreatedAt)
    SELECT @DemoActor,N'ClientRelationshipCreated',N'ClientRelationships',CONVERT(nvarchar(80),r.RelationshipId),CONCAT(N'{"childClientId":',r.ChildClientId,N',"parentClientId":',r.ParentClientId,N',"relationshipType":"',r.RelationshipType,N'","isLegalRepresentative":',CASE WHEN r.IsLegalRepresentative=1 THEN N'true' ELSE N'false' END,N'}'),CAST(N'20230102' AS datetime2(7))
    FROM dbo.ClientRelationships r JOIN @DemoRelationships d ON r.ChildClientId=d.ChildClientId AND r.ParentClientId=d.ParentClientId
    WHERE NOT EXISTS (SELECT 1 FROM dbo.AuditLogs a WHERE a.Entity=N'ClientRelationships' AND a.EntityId=CONVERT(nvarchar(80),r.RelationshipId) AND a.Action=N'ClientRelationshipCreated');
    INSERT dbo.AuditLogs(UserId,Action,Entity,EntityId,Details,CreatedAt)
    SELECT @DemoActor,N'ClientProductCreated',N'ClientProducts',CONVERT(nvarchar(80),d.ClientProductId),CONCAT(N'{"clientId":',d.ClientId,N',"componentId":',d.ComponentId,N',"status":"',CASE WHEN d.FixtureKey IN (N'GrowOlga',N'InsuranceNina',N'ControlAlex',N'GiftAlex',N'GiftNina') THEN N'Active' ELSE d.Status END,N'","serviceStatus":"',CASE WHEN d.FixtureKey=N'GrowOlga' THEN N'Open' WHEN d.FixtureKey IN (N'InsuranceNina',N'ControlAlex') THEN N'Active' WHEN d.FixtureKey IN (N'GiftAlex',N'GiftNina') THEN N'Assigned' ELSE d.ServiceStatus END,N'"}'),CAST(d.StartDate AS datetime2(7))
    FROM @DemoProducts d WHERE d.ClientProductId IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM dbo.AuditLogs a WHERE a.Entity=N'ClientProducts' AND a.EntityId=CONVERT(nvarchar(80),d.ClientProductId) AND a.Action=N'ClientProductCreated');
    INSERT dbo.AuditLogs(UserId,Action,Entity,EntityId,Details,CreatedAt)
    SELECT @DemoActor,N'ClientProductStatusChanged',N'ClientProducts',CONVERT(nvarchar(80),d.ClientProductId),CONCAT(N'{"previousStatus":"Active","status":"',d.Status,N'","previousServiceStatus":"',CASE WHEN d.FixtureKey=N'GrowOlga' THEN N'Open' WHEN d.FixtureKey IN (N'GiftAlex',N'GiftNina') THEN N'Assigned' ELSE N'Active' END,N'","serviceStatus":"',d.ServiceStatus,N'"}'),DATEADD(second,1,CAST(COALESCE(d.EndDate,DATEADD(day,1,d.StartDate)) AS datetime2(7)))
    FROM @DemoProducts d WHERE d.FixtureKey IN (N'GrowOlga',N'InsuranceNina',N'ControlAlex',N'GiftAlex',N'GiftNina') AND d.ClientProductId IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM dbo.AuditLogs a WHERE a.Entity=N'ClientProducts' AND a.EntityId=CONVERT(nvarchar(80),d.ClientProductId) AND a.Action=N'ClientProductStatusChanged');
    INSERT dbo.AuditLogs(UserId,Action,Entity,EntityId,Details,CreatedAt)
    SELECT @DemoActor,N'ClientGiftAssigned',N'GiftIssuances',CONVERT(nvarchar(80),g.GiftIssuanceId),CONCAT(N'{"clientId":',g.ClientId,N',"giftId":',g.GiftId,N',"status":"',CASE WHEN g.Status=N'Issued' THEN N'Assigned' ELSE g.Status END,N'"}'),CAST(p.StartDate AS datetime2(7))
    FROM @DemoProducts p JOIN dbo.GiftIssuances g ON g.ClientProductId=p.ClientProductId
    WHERE p.FixtureKey IN (N'GiftEgor',N'GiftAlex',N'GiftNina',N'GiftOlga')
      AND NOT EXISTS (SELECT 1 FROM dbo.AuditLogs a WHERE a.Entity=N'GiftIssuances' AND a.EntityId=CONVERT(nvarchar(80),g.GiftIssuanceId) AND a.Action=N'ClientGiftAssigned');
    INSERT dbo.AuditLogs(UserId,Action,Entity,EntityId,Details,CreatedAt)
    SELECT @DemoActor,N'ClientGiftIssued',N'GiftIssuances',CONVERT(nvarchar(80),g.GiftIssuanceId),CONCAT(N'{"clientId":',g.ClientId,N',"giftId":',g.GiftId,N',"status":"Issued","giftDate":"',CONVERT(nvarchar(10),g.GiftDate,23),N'"}'),DATEADD(second,2,CAST(g.GiftDate AS datetime2(7)))
    FROM dbo.GiftIssuances g JOIN @DemoProducts p ON p.ClientProductId=g.ClientProductId
    WHERE p.FixtureKey IN (N'GiftAlex',N'GiftNina') AND g.Status=N'Issued'
      AND NOT EXISTS (SELECT 1 FROM dbo.AuditLogs a WHERE a.Entity=N'GiftIssuances' AND a.EntityId=CONVERT(nvarchar(80),g.GiftIssuanceId) AND a.Action=N'ClientGiftIssued');

    /* Нина — исторический пример деактивации: переводим только новую фикстуру, не меняем существующие данные. */
    IF EXISTS (SELECT 1 FROM @InsertedDemoClients WHERE ClientId=@Nina)
    BEGIN
        UPDATE dbo.Clients SET Status=N'Inactive',UpdatedAt=CAST(N'20260401' AS datetime2(7)) WHERE ClientId=@Nina;
        INSERT dbo.AuditLogs(UserId,Action,Entity,EntityId,Details,CreatedAt)
        VALUES(@DemoActor,N'ClientStatusChanged',N'Clients',CONVERT(nvarchar(80),@Nina),N'{"previousStatus":"Active","status":"Inactive"}',CAST(N'20260401' AS datetime2(7)));
    END;
END;

COMMIT TRANSACTION;
GO

SELECT t.name AS ClientModuleTable FROM sys.tables t WHERE t.schema_id=SCHEMA_ID(N'dbo') AND t.name IN (N'Clients',N'ClientRelationships',N'ClientProducts',N'DepositDetails',N'CardDetails',N'InsuranceDetails',N'ComponentServiceSettings',N'GiftCatalog',N'GiftIssuances') ORDER BY t.name;
SELECT c.Id,c.Name,c.Status,s.ServiceCategory,s.ServiceCode FROM dbo.Components c JOIN dbo.ComponentServiceSettings s ON s.ComponentId=c.Id JOIN dbo.Products p ON p.Id=c.ProductId WHERE p.Name=N'Детский' ORDER BY c.Name;
