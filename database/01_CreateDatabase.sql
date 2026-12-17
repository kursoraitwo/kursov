/* ChildProductDB. Выполнять целиком в SSMS (SQL Server 2019/2022 Express или новее).
   Скрипт идемпотентен: существующие данные не удаляет. Безопасно повторять.
   Индексы создаются динамически после проверки, чтобы повторный запуск не давал ошибок IntelliSense. */
SET NOCOUNT ON;
SET XACT_ABORT ON;
USE [master];
GO
IF DB_ID(N'ChildProductDB') IS NULL
BEGIN
    EXEC(N'CREATE DATABASE [ChildProductDB] COLLATE Cyrillic_General_100_CI_AS');
END;
GO
USE [ChildProductDB];
GO
PRINT N'ChildProductDB: создание или обновление схемы; существующие данные не удаляются.';
IF OBJECT_ID(N'dbo.Roles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Roles (
        Id int NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
        Code nvarchar(32) COLLATE Latin1_General_100_CI_AS NOT NULL CONSTRAINT UQ_Roles_Code UNIQUE,
        Name nvarchar(100) NOT NULL
    );
END;
GO
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Id=1) INSERT dbo.Roles(Id,Code,Name) VALUES(1,N'Admin',N'Администратор');
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Id=2) INSERT dbo.Roles(Id,Code,Name) VALUES(2,N'Head',N'Руководитель');
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Id=3) INSERT dbo.Roles(Id,Code,Name) VALUES(3,N'ProductManager',N'Менеджер продукта');
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Id=4) INSERT dbo.Roles(Id,Code,Name) VALUES(4,N'Analyst',N'Аналитик');
GO
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
        Login nvarchar(64) COLLATE Latin1_General_100_CI_AS NOT NULL CONSTRAINT UQ_Users_Login UNIQUE,
        FullName nvarchar(200) NOT NULL,
        RoleId int NOT NULL CONSTRAINT FK_Users_Roles FOREIGN KEY REFERENCES dbo.Roles(Id),
        PasswordHash varbinary(32) NOT NULL,
        PasswordSalt varbinary(16) NOT NULL,
        PasswordIterations int NOT NULL CONSTRAINT DF_Users_Iterations DEFAULT(210000),
        SecurityStamp uniqueidentifier NOT NULL CONSTRAINT DF_Users_Stamp DEFAULT(NEWID()),
        IsActive bit NOT NULL CONSTRAINT DF_Users_Active DEFAULT(1),
        CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_Users_Created DEFAULT(SYSUTCDATETIME()),
        UpdatedAt datetime2(7) NOT NULL CONSTRAINT DF_Users_Updated DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT CK_Users_Login CHECK (LEN(LTRIM(RTRIM(Login))) >= 3),
        CONSTRAINT CK_Users_FullName CHECK (LEN(LTRIM(RTRIM(FullName))) > 0),
        CONSTRAINT CK_Users_Hash CHECK (DATALENGTH(PasswordHash)=32 AND DATALENGTH(PasswordSalt)=16 AND PasswordIterations BETWEEN 100000 AND 1000000)
    );
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Users') AND name=N'IX_Users_RoleActive')
    EXEC(N'CREATE INDEX IX_Users_RoleActive ON dbo.Users(RoleId,IsActive)');
GO
IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Products (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
        Name nvarchar(200) NOT NULL CONSTRAINT UQ_Products_Name UNIQUE,
        Description nvarchar(2000) NOT NULL CONSTRAINT DF_Products_Description DEFAULT(N''),
        TargetAudience nvarchar(500) NOT NULL CONSTRAINT DF_Products_Audience DEFAULT(N''),
        Status nvarchar(24) NOT NULL CONSTRAINT DF_Products_Status DEFAULT(N'Active'),
        OwnerId int NULL CONSTRAINT FK_Products_Owner FOREIGN KEY REFERENCES dbo.Users(Id),
        CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_Products_Created DEFAULT(SYSUTCDATETIME()),
        UpdatedAt datetime2(7) NOT NULL CONSTRAINT DF_Products_Updated DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT CK_Products_Name CHECK (LEN(LTRIM(RTRIM(Name))) > 0),
        CONSTRAINT CK_Products_Status CHECK (Status IN (N'Draft',N'Active',N'Archived'))
    );
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Products') AND name=N'IX_Products_StatusOwner')
    EXEC(N'CREATE INDEX IX_Products_StatusOwner ON dbo.Products(Status,OwnerId)');
GO
IF OBJECT_ID(N'dbo.DictionaryItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DictionaryItems (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_DictionaryItems PRIMARY KEY,
        Category nvarchar(40) NOT NULL,
        -- Коды сохраняют Latin1; при JOIN с бизнес-таблицами запросы используют d.Code COLLATE DATABASE_DEFAULT.
        Code nvarchar(64) COLLATE Latin1_General_100_CI_AS NOT NULL,
        Name nvarchar(120) NOT NULL,
        SortOrder int NOT NULL CONSTRAINT DF_DictionaryItems_Sort DEFAULT(0),
        IsActive bit NOT NULL CONSTRAINT DF_DictionaryItems_Active DEFAULT(1),
        CONSTRAINT UQ_DictionaryItems_CategoryCode UNIQUE(Category,Code),
        CONSTRAINT CK_DictionaryItems_Category CHECK (Category IN (N'ComponentType',N'Priority',N'RiskLevel',N'KpiUnit')),
        CONSTRAINT CK_DictionaryItems_Required CHECK (LEN(LTRIM(RTRIM(Code)))>0 AND LEN(LTRIM(RTRIM(Name)))>0),
        CONSTRAINT CK_DictionaryItems_Sort CHECK (SortOrder BETWEEN 0 AND 10000)
    );
END;
GO
IF NOT EXISTS (SELECT 1 FROM dbo.DictionaryItems WHERE Category=N'ComponentType' AND Code=N'Card') INSERT dbo.DictionaryItems(Category,Code,Name,SortOrder) VALUES(N'ComponentType',N'Card',N'Банковская карта',1);
IF NOT EXISTS (SELECT 1 FROM dbo.DictionaryItems WHERE Category=N'ComponentType' AND Code=N'Account') INSERT dbo.DictionaryItems(Category,Code,Name,SortOrder) VALUES(N'ComponentType',N'Account',N'Счёт',2);
IF NOT EXISTS (SELECT 1 FROM dbo.DictionaryItems WHERE Category=N'ComponentType' AND Code=N'Service') INSERT dbo.DictionaryItems(Category,Code,Name,SortOrder) VALUES(N'ComponentType',N'Service',N'Сервис',3);
IF NOT EXISTS (SELECT 1 FROM dbo.DictionaryItems WHERE Category=N'ComponentType' AND Code=N'Digital') INSERT dbo.DictionaryItems(Category,Code,Name,SortOrder) VALUES(N'ComponentType',N'Digital',N'Цифровой канал',4);
IF NOT EXISTS (SELECT 1 FROM dbo.DictionaryItems WHERE Category=N'Priority' AND Code=N'Low') INSERT dbo.DictionaryItems(Category,Code,Name,SortOrder) VALUES(N'Priority',N'Low',N'Низкий',1);
IF NOT EXISTS (SELECT 1 FROM dbo.DictionaryItems WHERE Category=N'Priority' AND Code=N'Medium') INSERT dbo.DictionaryItems(Category,Code,Name,SortOrder) VALUES(N'Priority',N'Medium',N'Средний',2);
IF NOT EXISTS (SELECT 1 FROM dbo.DictionaryItems WHERE Category=N'Priority' AND Code=N'High') INSERT dbo.DictionaryItems(Category,Code,Name,SortOrder) VALUES(N'Priority',N'High',N'Высокий',3);
IF NOT EXISTS (SELECT 1 FROM dbo.DictionaryItems WHERE Category=N'RiskLevel' AND Code=N'Low') INSERT dbo.DictionaryItems(Category,Code,Name,SortOrder) VALUES(N'RiskLevel',N'Low',N'Низкий',1);
IF NOT EXISTS (SELECT 1 FROM dbo.DictionaryItems WHERE Category=N'RiskLevel' AND Code=N'Medium') INSERT dbo.DictionaryItems(Category,Code,Name,SortOrder) VALUES(N'RiskLevel',N'Medium',N'Средний',2);
IF NOT EXISTS (SELECT 1 FROM dbo.DictionaryItems WHERE Category=N'RiskLevel' AND Code=N'High') INSERT dbo.DictionaryItems(Category,Code,Name,SortOrder) VALUES(N'RiskLevel',N'High',N'Высокий',3);
IF NOT EXISTS (SELECT 1 FROM dbo.DictionaryItems WHERE Category=N'KpiUnit' AND Code=N'Count') INSERT dbo.DictionaryItems(Category,Code,Name,SortOrder) VALUES(N'KpiUnit',N'Count',N'Количество',1);
IF NOT EXISTS (SELECT 1 FROM dbo.DictionaryItems WHERE Category=N'KpiUnit' AND Code=N'Percent') INSERT dbo.DictionaryItems(Category,Code,Name,SortOrder) VALUES(N'KpiUnit',N'Percent',N'Процент',2);
IF NOT EXISTS (SELECT 1 FROM dbo.DictionaryItems WHERE Category=N'KpiUnit' AND Code=N'Currency') INSERT dbo.DictionaryItems(Category,Code,Name,SortOrder) VALUES(N'KpiUnit',N'Currency',N'Денежная сумма',3);
GO
IF OBJECT_ID(N'dbo.Components', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Components (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Components PRIMARY KEY,
        ProductId int NOT NULL CONSTRAINT FK_Components_Product FOREIGN KEY REFERENCES dbo.Products(Id),
        Name nvarchar(200) NOT NULL,
        Type nvarchar(64) NOT NULL,
        Description nvarchar(2000) NOT NULL CONSTRAINT DF_Components_Description DEFAULT(N''),
        Status nvarchar(24) NOT NULL CONSTRAINT DF_Components_Status DEFAULT(N'Active'),
        CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_Components_Created DEFAULT(SYSUTCDATETIME()),
        UpdatedAt datetime2(7) NOT NULL CONSTRAINT DF_Components_Updated DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT UQ_Components_ProductName UNIQUE(ProductId,Name),
        CONSTRAINT CK_Components_Name CHECK (LEN(LTRIM(RTRIM(Name)))>0 AND LEN(LTRIM(RTRIM(Type)))>0),
        CONSTRAINT CK_Components_Status CHECK (Status IN (N'Draft',N'Active',N'Archived'))
    );
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Components') AND name=N'IX_Components_ProductStatus')
    EXEC(N'CREATE INDEX IX_Components_ProductStatus ON dbo.Components(ProductId,Status)');
GO
IF OBJECT_ID(N'dbo.Initiatives', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Initiatives (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Initiatives PRIMARY KEY,
        ProductId int NOT NULL CONSTRAINT FK_Initiatives_Product FOREIGN KEY REFERENCES dbo.Products(Id),
        ComponentId int NULL CONSTRAINT FK_Initiatives_Component FOREIGN KEY REFERENCES dbo.Components(Id),
        Title nvarchar(250) NOT NULL,
        Description nvarchar(4000) NOT NULL CONSTRAINT DF_Initiatives_Description DEFAULT(N''),
        Priority nvarchar(64) NOT NULL,
        Status nvarchar(24) NOT NULL CONSTRAINT DF_Initiatives_Status DEFAULT(N'Draft'),
        ProposedBy int NOT NULL CONSTRAINT FK_Initiatives_Proposer FOREIGN KEY REFERENCES dbo.Users(Id),
        ApprovedBy int NULL CONSTRAINT FK_Initiatives_Approver FOREIGN KEY REFERENCES dbo.Users(Id),
        DecisionAt datetime2(7) NULL,
        DecisionComment nvarchar(2000) NOT NULL CONSTRAINT DF_Initiatives_Comment DEFAULT(N''),
        CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_Initiatives_Created DEFAULT(SYSUTCDATETIME()),
        UpdatedAt datetime2(7) NOT NULL CONSTRAINT DF_Initiatives_Updated DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT UQ_Initiatives_ProductTitle UNIQUE(ProductId,Title),
        CONSTRAINT CK_Initiatives_Title CHECK (LEN(LTRIM(RTRIM(Title)))>0 AND LEN(LTRIM(RTRIM(Priority)))>0),
        CONSTRAINT CK_Initiatives_Status CHECK (Status IN (N'Draft',N'Pending',N'Approved',N'Rejected')),
        CONSTRAINT CK_Initiatives_Decision CHECK ((Status IN (N'Approved',N'Rejected') AND ApprovedBy IS NOT NULL AND DecisionAt IS NOT NULL) OR (Status IN (N'Draft',N'Pending') AND ApprovedBy IS NULL AND DecisionAt IS NULL))
    );
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Initiatives') AND name=N'IX_Initiatives_ProductStatus')
    EXEC(N'CREATE INDEX IX_Initiatives_ProductStatus ON dbo.Initiatives(ProductId,Status)');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Initiatives') AND name=N'IX_Initiatives_Component')
    EXEC(N'CREATE INDEX IX_Initiatives_Component ON dbo.Initiatives(ComponentId)');
GO
IF OBJECT_ID(N'dbo.Tasks', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Tasks (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Tasks PRIMARY KEY,
        ProductId int NOT NULL CONSTRAINT FK_Tasks_Product FOREIGN KEY REFERENCES dbo.Products(Id),
        InitiativeId int NULL CONSTRAINT FK_Tasks_Initiative FOREIGN KEY REFERENCES dbo.Initiatives(Id) ON DELETE SET NULL,
        ComponentId int NULL CONSTRAINT FK_Tasks_Component FOREIGN KEY REFERENCES dbo.Components(Id) ON DELETE SET NULL,
        Title nvarchar(250) NOT NULL,
        Description nvarchar(4000) NOT NULL CONSTRAINT DF_Tasks_Description DEFAULT(N''),
        AssigneeId int NULL CONSTRAINT FK_Tasks_Assignee FOREIGN KEY REFERENCES dbo.Users(Id),
        CreatedBy int NOT NULL CONSTRAINT FK_Tasks_Creator FOREIGN KEY REFERENCES dbo.Users(Id),
        Status nvarchar(24) NOT NULL CONSTRAINT DF_Tasks_Status DEFAULT(N'New'),
        Priority nvarchar(64) NOT NULL,
        DueDate date NULL,
        CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_Tasks_Created DEFAULT(SYSUTCDATETIME()),
        UpdatedAt datetime2(7) NOT NULL CONSTRAINT DF_Tasks_Updated DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT UQ_Tasks_ProductTitle UNIQUE(ProductId,Title),
        CONSTRAINT CK_Tasks_Title CHECK (LEN(LTRIM(RTRIM(Title)))>0 AND LEN(LTRIM(RTRIM(Priority)))>0),
        CONSTRAINT CK_Tasks_Status CHECK (Status IN (N'New',N'InProgress',N'Done',N'Blocked'))
    );
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Tasks') AND name=N'IX_Tasks_ProductStatusDue')
    EXEC(N'CREATE INDEX IX_Tasks_ProductStatusDue ON dbo.Tasks(ProductId,Status,DueDate)');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Tasks') AND name=N'IX_Tasks_Assignee')
    EXEC(N'CREATE INDEX IX_Tasks_Assignee ON dbo.Tasks(AssigneeId)');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Tasks') AND name=N'IX_Tasks_Initiative')
    EXEC(N'CREATE INDEX IX_Tasks_Initiative ON dbo.Tasks(InitiativeId)');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Tasks') AND name=N'IX_Tasks_Component')
    EXEC(N'CREATE INDEX IX_Tasks_Component ON dbo.Tasks(ComponentId)');
GO
IF OBJECT_ID(N'dbo.Risks', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Risks (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Risks PRIMARY KEY,
        ProductId int NOT NULL CONSTRAINT FK_Risks_Product FOREIGN KEY REFERENCES dbo.Products(Id),
        InitiativeId int NULL CONSTRAINT FK_Risks_Initiative FOREIGN KEY REFERENCES dbo.Initiatives(Id) ON DELETE SET NULL,
        Title nvarchar(250) NOT NULL,
        Description nvarchar(4000) NOT NULL CONSTRAINT DF_Risks_Description DEFAULT(N''),
        Level nvarchar(64) NOT NULL,
        Probability int NOT NULL,
        Impact int NOT NULL,
        Mitigation nvarchar(4000) NOT NULL CONSTRAINT DF_Risks_Mitigation DEFAULT(N''),
        OwnerId int NULL CONSTRAINT FK_Risks_Owner FOREIGN KEY REFERENCES dbo.Users(Id),
        Status nvarchar(24) NOT NULL CONSTRAINT DF_Risks_Status DEFAULT(N'Open'),
        CreatedBy int NOT NULL CONSTRAINT FK_Risks_Creator FOREIGN KEY REFERENCES dbo.Users(Id),
        CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_Risks_Created DEFAULT(SYSUTCDATETIME()),
        UpdatedAt datetime2(7) NOT NULL CONSTRAINT DF_Risks_Updated DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT UQ_Risks_ProductTitle UNIQUE(ProductId,Title),
        CONSTRAINT CK_Risks_Required CHECK (LEN(LTRIM(RTRIM(Title)))>0 AND LEN(LTRIM(RTRIM(Level)))>0),
        CONSTRAINT CK_Risks_Scores CHECK (Probability BETWEEN 1 AND 5 AND Impact BETWEEN 1 AND 5),
        CONSTRAINT CK_Risks_Status CHECK (Status IN (N'Open',N'InProgress',N'Closed'))
    );
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Risks') AND name=N'IX_Risks_ProductStatus')
    EXEC(N'CREATE INDEX IX_Risks_ProductStatus ON dbo.Risks(ProductId,Status)');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Risks') AND name=N'IX_Risks_Initiative')
    EXEC(N'CREATE INDEX IX_Risks_Initiative ON dbo.Risks(InitiativeId)');
GO
IF OBJECT_ID(N'dbo.KPI', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.KPI (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_KPI PRIMARY KEY,
        ProductId int NOT NULL CONSTRAINT FK_KPI_Product FOREIGN KEY REFERENCES dbo.Products(Id),
        ComponentId int NULL CONSTRAINT FK_KPI_Component FOREIGN KEY REFERENCES dbo.Components(Id) ON DELETE SET NULL,
        Name nvarchar(200) NOT NULL,
        Description nvarchar(2000) NOT NULL CONSTRAINT DF_KPI_Description DEFAULT(N''),
        Unit nvarchar(64) NOT NULL,
        Direction nvarchar(24) NOT NULL CONSTRAINT DF_KPI_Direction DEFAULT(N'HigherIsBetter'),
        CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_KPI_Created DEFAULT(SYSUTCDATETIME()),
        UpdatedAt datetime2(7) NOT NULL CONSTRAINT DF_KPI_Updated DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT UQ_KPI_ProductName UNIQUE(ProductId,Name),
        CONSTRAINT CK_KPI_Required CHECK (LEN(LTRIM(RTRIM(Name)))>0 AND LEN(LTRIM(RTRIM(Unit)))>0),
        CONSTRAINT CK_KPI_Direction CHECK (Direction IN (N'HigherIsBetter',N'LowerIsBetter'))
    );
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.KPI') AND name=N'IX_KPI_ProductComponent')
    EXEC(N'CREATE INDEX IX_KPI_ProductComponent ON dbo.KPI(ProductId,ComponentId)');
GO
IF OBJECT_ID(N'dbo.KPIValues', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.KPIValues (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_KPIValues PRIMARY KEY,
        KpiId int NOT NULL CONSTRAINT FK_KPIValues_KPI FOREIGN KEY REFERENCES dbo.KPI(Id) ON DELETE CASCADE,
        PeriodStart date NOT NULL,
        PlanValue decimal(18,4) NULL,
        ActualValue decimal(18,4) NULL,
        Comment nvarchar(2000) NOT NULL CONSTRAINT DF_KPIValues_Comment DEFAULT(N''),
        UpdatedBy int NOT NULL CONSTRAINT FK_KPIValues_User FOREIGN KEY REFERENCES dbo.Users(Id),
        CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_KPIValues_Created DEFAULT(SYSUTCDATETIME()),
        UpdatedAt datetime2(7) NOT NULL CONSTRAINT DF_KPIValues_Updated DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT UQ_KPIValues_KpiPeriod UNIQUE(KpiId,PeriodStart),
        CONSTRAINT CK_KPIValues_Period CHECK (DAY(PeriodStart)=1),
        CONSTRAINT CK_KPIValues_Values CHECK ((PlanValue IS NOT NULL OR ActualValue IS NOT NULL) AND (PlanValue IS NULL OR PlanValue>=0) AND (ActualValue IS NULL OR ActualValue>=0))
    );
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.KPIValues') AND name=N'IX_KPIValues_Period')
    EXEC(N'CREATE INDEX IX_KPIValues_Period ON dbo.KPIValues(PeriodStart,KpiId)');
GO
IF OBJECT_ID(N'dbo.Documents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Documents (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Documents PRIMARY KEY,
        ProductId int NOT NULL CONSTRAINT FK_Documents_Product FOREIGN KEY REFERENCES dbo.Products(Id),
        InitiativeId int NULL CONSTRAINT FK_Documents_Initiative FOREIGN KEY REFERENCES dbo.Initiatives(Id) ON DELETE SET NULL,
        Title nvarchar(250) NOT NULL,
        FileName nvarchar(255) NOT NULL,
        ContentType nvarchar(150) NOT NULL,
        Content varbinary(max) NOT NULL,
        UploadedBy int NOT NULL CONSTRAINT FK_Documents_User FOREIGN KEY REFERENCES dbo.Users(Id),
        CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_Documents_Created DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT CK_Documents_Required CHECK (LEN(LTRIM(RTRIM(Title)))>0 AND LEN(LTRIM(RTRIM(FileName)))>0 AND LEN(LTRIM(RTRIM(ContentType)))>0),
        CONSTRAINT CK_Documents_Size CHECK (DATALENGTH(Content)>0 AND DATALENGTH(Content)<=10485760)
    );
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Documents') AND name=N'IX_Documents_ProductInitiative')
    EXEC(N'CREATE INDEX IX_Documents_ProductInitiative ON dbo.Documents(ProductId,InitiativeId)');
GO
IF OBJECT_ID(N'dbo.AuditLogs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditLogs (
        Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_AuditLogs PRIMARY KEY,
        UserId int NULL CONSTRAINT FK_AuditLogs_User FOREIGN KEY REFERENCES dbo.Users(Id),
        Action nvarchar(100) NOT NULL,
        Entity nvarchar(80) NOT NULL,
        EntityId nvarchar(80) NULL,
        Details nvarchar(max) NOT NULL CONSTRAINT DF_AuditLogs_Details DEFAULT(N''),
        CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_AuditLogs_Created DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT CK_AuditLogs_Required CHECK (LEN(LTRIM(RTRIM(Action)))>0 AND LEN(LTRIM(RTRIM(Entity)))>0)
    );
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AuditLogs') AND name=N'IX_AuditLogs_Created')
    EXEC(N'CREATE INDEX IX_AuditLogs_Created ON dbo.AuditLogs(CreatedAt DESC,Id DESC)');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AuditLogs') AND name=N'IX_AuditLogs_User')
    EXEC(N'CREATE INDEX IX_AuditLogs_User ON dbo.AuditLogs(UserId,CreatedAt DESC)');
GO
PRINT N'ChildProductDB: базовая схема готова. Выполните 02_SeedData.sql, AddClientsModule.sql и 03_Verify.sql для всех тестовых данных и проверки.';
