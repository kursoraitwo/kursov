/* ChildProductDB — модуль клиентов и комплексного продукта «Детский».
   Выполнять целиком в SSMS после database/01_CreateDatabase.sql и database/02_SeedData.sql.
   Скрипт идемпотентен: не удаляет и не пересоздаёт базу, существующие таблицы и данные.
   Все ставки/суммы в настройках ниже — учебные начальные значения и редактируются менеджером. */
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

/* По желанию: замените 0 на 1 для вымышленных клиентов и связей; повторный запуск не дублирует их. */
DECLARE @SeedDemoClients bit=0;
IF @SeedDemoClients=1
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.Clients WHERE LastName=N'ДемоРебёнок' AND FirstName=N'Алекс') INSERT dbo.Clients(LastName,FirstName,BirthDate,ClientType,Phone,Status) VALUES(N'ДемоРебёнок',N'Алекс','20140510',N'Child',NULL,N'Active');
    IF NOT EXISTS (SELECT 1 FROM dbo.Clients WHERE LastName=N'ДемоРодитель' AND FirstName=N'Мария') INSERT dbo.Clients(LastName,FirstName,BirthDate,ClientType,Phone,Status) VALUES(N'ДемоРодитель',N'Мария','19850915',N'Parent',NULL,N'Active');
    IF NOT EXISTS (SELECT 1 FROM dbo.Clients WHERE LastName=N'ДемоРодитель' AND FirstName=N'Иван') INSERT dbo.Clients(LastName,FirstName,BirthDate,ClientType,Phone,Status) VALUES(N'ДемоРодитель',N'Иван','19820320',N'Parent',NULL,N'Active');
    DECLARE @Child int=(SELECT TOP (1) ClientId FROM dbo.Clients WHERE LastName=N'ДемоРебёнок' AND FirstName=N'Алекс');
    DECLARE @Mother int=(SELECT TOP (1) ClientId FROM dbo.Clients WHERE LastName=N'ДемоРодитель' AND FirstName=N'Мария');
    DECLARE @Father int=(SELECT TOP (1) ClientId FROM dbo.Clients WHERE LastName=N'ДемоРодитель' AND FirstName=N'Иван');
    IF NOT EXISTS (SELECT 1 FROM dbo.ClientRelationships WHERE ChildClientId=@Child AND ParentClientId=@Mother) INSERT dbo.ClientRelationships(ChildClientId,ParentClientId,RelationshipType,IsLegalRepresentative) VALUES(@Child,@Mother,N'Mother',1);
    IF NOT EXISTS (SELECT 1 FROM dbo.ClientRelationships WHERE ChildClientId=@Child AND ParentClientId=@Father) INSERT dbo.ClientRelationships(ChildClientId,ParentClientId,RelationshipType,IsLegalRepresentative) VALUES(@Child,@Father,N'Father',1);
END;
COMMIT TRANSACTION;
GO

SELECT t.name AS ClientModuleTable FROM sys.tables t WHERE t.schema_id=SCHEMA_ID(N'dbo') AND t.name IN (N'Clients',N'ClientRelationships',N'ClientProducts',N'DepositDetails',N'CardDetails',N'InsuranceDetails',N'ComponentServiceSettings',N'GiftCatalog',N'GiftIssuances') ORDER BY t.name;
SELECT c.Id,c.Name,c.Status,s.ServiceCategory,s.ServiceCode FROM dbo.Components c JOIN dbo.ComponentServiceSettings s ON s.ComponentId=c.Id JOIN dbo.Products p ON p.Id=c.ProductId WHERE p.Name=N'Детский' ORDER BY c.Name;
