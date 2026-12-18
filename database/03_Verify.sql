/* ChildProductDB — проверка схемы и тестовых данных.
   Выполнять после 01_CreateDatabase.sql, 02_SeedData.sql и AddClientsModule.sql.
   MissingTable/MissingIndex/MissingDictionaryCode/EmptyTable/MissingDemoData/DataIntegrityIssues должны быть пусты. */
SET NOCOUNT ON;
USE [ChildProductDB];
GO
DECLARE @Expected TABLE (Name sysname NOT NULL PRIMARY KEY,MinimumRows int NOT NULL);
INSERT @Expected(Name,MinimumRows) VALUES
    (N'Roles',4),(N'Users',4),(N'Products',1),(N'DictionaryItems',13),(N'Components',11),(N'Initiatives',4),(N'Tasks',4),(N'Risks',2),(N'KPI',3),(N'KPIValues',5),(N'Documents',1),(N'AuditLogs',1),
    (N'Clients',8),(N'ClientRelationships',6),(N'ClientProducts',13),(N'DepositDetails',3),(N'CardDetails',3),(N'InsuranceDetails',2),(N'ComponentServiceSettings',7),(N'GiftCatalog',4),(N'GiftIssuances',4);
DECLARE @ExpectedIndexes TABLE (TableName sysname NOT NULL,IndexName sysname NOT NULL,PRIMARY KEY(TableName,IndexName));
INSERT @ExpectedIndexes(TableName,IndexName) VALUES
    (N'Users',N'IX_Users_RoleActive'),(N'Products',N'IX_Products_StatusOwner'),(N'Components',N'IX_Components_ProductStatus'),(N'Initiatives',N'IX_Initiatives_ProductStatus'),(N'Initiatives',N'IX_Initiatives_Component'),(N'Tasks',N'IX_Tasks_ProductStatusDue'),(N'Tasks',N'IX_Tasks_Assignee'),(N'Tasks',N'IX_Tasks_Initiative'),(N'Tasks',N'IX_Tasks_Component'),(N'Risks',N'IX_Risks_ProductStatus'),(N'Risks',N'IX_Risks_Initiative'),(N'KPI',N'IX_KPI_ProductComponent'),(N'KPIValues',N'IX_KPIValues_Period'),(N'Documents',N'IX_Documents_ProductInitiative'),(N'AuditLogs',N'IX_AuditLogs_Created'),(N'AuditLogs',N'IX_AuditLogs_User'),
    (N'Clients',N'IX_Clients_Search'),(N'Clients',N'IX_Clients_TypeStatus'),(N'ClientRelationships',N'IX_ClientRelationships_Parent'),(N'ClientProducts',N'IX_ClientProducts_ClientStatus'),(N'ClientProducts',N'IX_ClientProducts_Component'),(N'CardDetails',N'IX_CardDetails_Child'),(N'CardDetails',N'IX_CardDetails_Parent'),(N'ComponentServiceSettings',N'UQ_ComponentServiceSettings_Code'),(N'GiftIssuances',N'IX_GiftIssuances_Client'),(N'GiftIssuances',N'IX_GiftIssuances_Gift');

SELECT e.Name AS MissingTable
FROM @Expected e
WHERE NOT EXISTS (SELECT 1 FROM sys.tables t WHERE t.schema_id=SCHEMA_ID(N'dbo') AND t.name=e.Name)
ORDER BY e.Name;

SELECT e.TableName,e.IndexName AS MissingIndex
FROM @ExpectedIndexes e
WHERE NOT EXISTS (SELECT 1 FROM sys.indexes i JOIN sys.tables t ON t.object_id=i.object_id WHERE t.schema_id=SCHEMA_ID(N'dbo') AND t.name=e.TableName AND i.name=e.IndexName)
ORDER BY e.TableName,e.IndexName;

SELECT (SELECT COUNT(*) FROM @Expected) AS ExpectedTables,(SELECT COUNT(*) FROM @ExpectedIndexes) AS ExpectedIndexes;
SELECT t.name AS TableName FROM sys.tables t WHERE t.schema_id=SCHEMA_ID(N'dbo') AND t.is_ms_shipped=0 ORDER BY t.name;

DECLARE @Counts TABLE (TableName sysname NOT NULL PRIMARY KEY,[Rows] int NOT NULL);
DECLARE @countsSql nvarchar(max)=N'';
SELECT @countsSql=STRING_AGG(N'SELECT N'''+e.Name+N''' AS TableName, COUNT(*) AS [Rows] FROM dbo.'+QUOTENAME(e.Name),N' UNION ALL ')
FROM @Expected e
WHERE EXISTS (SELECT 1 FROM sys.tables t WHERE t.schema_id=SCHEMA_ID(N'dbo') AND t.name=e.Name);
IF @countsSql<>N'' INSERT @Counts(TableName,[Rows]) EXEC(N'SELECT * FROM ('+@countsSql+N') counts');
SELECT e.Name AS TableName,COALESCE(c.[Rows],0) AS [Rows],e.MinimumRows AS ExpectedMinimum
FROM @Expected e LEFT JOIN @Counts c ON c.TableName=e.Name ORDER BY e.Name;
SELECT e.Name AS EmptyTable FROM @Expected e JOIN @Counts c ON c.TableName=e.Name WHERE c.[Rows]=0 ORDER BY e.Name;
SELECT e.Name AS MissingDemoData,COALESCE(c.[Rows],0) AS [Rows],e.MinimumRows AS ExpectedMinimum
FROM @Expected e LEFT JOIN @Counts c ON c.TableName=e.Name WHERE COALESCE(c.[Rows],0)<e.MinimumRows ORDER BY e.Name;

IF OBJECT_ID(N'dbo.DictionaryItems',N'U') IS NOT NULL
    EXEC(N'SELECT e.Category,e.Code AS MissingDictionaryCode FROM (VALUES (N''ComponentType'',N''Card''),(N''ComponentType'',N''Account''),(N''ComponentType'',N''Service''),(N''ComponentType'',N''Digital''),(N''Priority'',N''Low''),(N''Priority'',N''Medium''),(N''Priority'',N''High''),(N''RiskLevel'',N''Low''),(N''RiskLevel'',N''Medium''),(N''RiskLevel'',N''High''),(N''KpiUnit'',N''Count''),(N''KpiUnit'',N''Percent''),(N''KpiUnit'',N''Currency'')) e(Category,Code) WHERE NOT EXISTS (SELECT 1 FROM dbo.DictionaryItems d WHERE d.Category=e.Category AND d.Code=e.Code) ORDER BY e.Category,e.Code');

IF OBJECT_ID(N'dbo.Clients',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.ClientRelationships',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.ClientProducts',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.DepositDetails',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.CardDetails',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.InsuranceDetails',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.ComponentServiceSettings',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.GiftCatalog',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.GiftIssuances',N'U') IS NOT NULL
BEGIN
    EXEC(N'SELECT N''Вымышленные клиенты'' AS DemoFixture,COUNT(*) AS [Rows],8 AS ExpectedMinimum FROM dbo.Clients WHERE LastName IN (N''ДемоРебёнок'',N''ДемоРодитель'')
        UNION ALL SELECT N''Связи вымышленных клиентов'',COUNT(*),6 FROM dbo.ClientRelationships r JOIN dbo.Clients c ON c.ClientId=r.ChildClientId JOIN dbo.Clients p ON p.ClientId=r.ParentClientId WHERE c.LastName=N''ДемоРебёнок'' AND p.LastName=N''ДемоРодитель''
        UNION ALL SELECT N''Подключения вымышленных клиентов'',COUNT(*),13 FROM dbo.ClientProducts cp JOIN dbo.Clients c ON c.ClientId=cp.ClientId WHERE c.LastName IN (N''ДемоРебёнок'',N''ДемоРодитель'')
        UNION ALL SELECT N''Вклады'',COUNT(*),3 FROM dbo.DepositDetails d JOIN dbo.ClientProducts cp ON cp.ClientProductId=d.ClientProductId JOIN dbo.Clients c ON c.ClientId=cp.ClientId WHERE c.LastName IN (N''ДемоРебёнок'',N''ДемоРодитель'')
        UNION ALL SELECT N''Карточки'',COUNT(*),3 FROM dbo.CardDetails d JOIN dbo.ClientProducts cp ON cp.ClientProductId=d.ClientProductId JOIN dbo.Clients c ON c.ClientId=cp.ClientId WHERE c.LastName IN (N''ДемоРебёнок'',N''ДемоРодитель'')
        UNION ALL SELECT N''Страхование'',COUNT(*),2 FROM dbo.InsuranceDetails d JOIN dbo.ClientProducts cp ON cp.ClientProductId=d.ClientProductId JOIN dbo.Clients c ON c.ClientId=cp.ClientId WHERE c.LastName IN (N''ДемоРебёнок'',N''ДемоРодитель'')
        UNION ALL SELECT N''Подарки: назначения и выдачи'',COUNT(*),4 FROM dbo.GiftIssuances g JOIN dbo.Clients c ON c.ClientId=g.ClientId WHERE c.LastName=N''ДемоРебёнок''
        UNION ALL SELECT N''Настройки семи услуг'',COUNT(*),7 FROM dbo.ComponentServiceSettings WHERE ServiceCode IN (N''DepositGrow'',N''DepositFuture'',N''CardRepresentative'',N''CardChildAdditional'',N''CardChildMain'',N''InsuranceChild'',N''GiftProgram'')
        UNION ALL SELECT N''Каталог подарков'',COUNT(*),4 FROM dbo.GiftCatalog WHERE Name IN (N''Копилка'',N''Ростомер'',N''Портативное зарядное устройство'',N''Учебный набор'') ORDER BY DemoFixture');

    EXEC(N'SELECT checks.CheckName,checks.Issues AS DataIntegrityIssues FROM (
        SELECT N''Подключение специализированной услуги без деталей'' AS CheckName,COUNT(*) AS Issues FROM dbo.ClientProducts cp JOIN dbo.ComponentServiceSettings s ON s.ComponentId=cp.ComponentId LEFT JOIN dbo.DepositDetails d ON d.ClientProductId=cp.ClientProductId LEFT JOIN dbo.CardDetails cd ON cd.ClientProductId=cp.ClientProductId LEFT JOIN dbo.InsuranceDetails i ON i.ClientProductId=cp.ClientProductId LEFT JOIN dbo.GiftIssuances g ON g.ClientProductId=cp.ClientProductId WHERE (s.ServiceCategory=N''Deposit'' AND d.DepositDetailId IS NULL) OR (s.ServiceCategory=N''Card'' AND cd.CardDetailId IS NULL) OR (s.ServiceCategory=N''Insurance'' AND i.InsuranceDetailId IS NULL) OR (s.ServiceCategory=N''Gift'' AND g.GiftIssuanceId IS NULL)
        UNION ALL SELECT N''Подарок и подключение относятся к разным клиентам'',COUNT(*) FROM dbo.GiftIssuances g JOIN dbo.ClientProducts cp ON cp.ClientProductId=g.ClientProductId WHERE g.ClientId<>cp.ClientId
        UNION ALL SELECT N''Страхование: представитель не является законным'',COUNT(*) FROM dbo.InsuranceDetails i JOIN dbo.ClientProducts cp ON cp.ClientProductId=i.ClientProductId LEFT JOIN dbo.ClientRelationships r ON r.ChildClientId=cp.ClientId AND r.ParentClientId=i.RepresentativeClientId AND r.IsLegalRepresentative=1 WHERE r.RelationshipId IS NULL
        UNION ALL SELECT N''Карточка: указанный представитель не связан с ребёнком'',COUNT(*) FROM dbo.CardDetails cd LEFT JOIN dbo.ClientRelationships r ON r.ChildClientId=cd.RelatedChildClientId AND r.ParentClientId=cd.RelatedParentClientId WHERE cd.RelatedParentClientId IS NOT NULL AND r.RelationshipId IS NULL
        UNION ALL SELECT N''Карточка представителя: связь не является законной'',COUNT(*) FROM dbo.CardDetails cd LEFT JOIN dbo.ClientRelationships r ON r.ChildClientId=cd.RelatedChildClientId AND r.ParentClientId=cd.CardholderClientId AND r.IsLegalRepresentative=1 WHERE cd.CardType IN (N''Representative'',N''Карточка представителя'') AND r.RelationshipId IS NULL
        UNION ALL SELECT N''Вклад: указанный представитель не связан с ребёнком'',COUNT(*) FROM dbo.DepositDetails d JOIN dbo.ClientProducts cp ON cp.ClientProductId=d.ClientProductId LEFT JOIN dbo.ClientRelationships r ON r.ChildClientId=cp.ClientId AND r.ParentClientId=d.RepresentativeClientId WHERE d.RepresentativeClientId IS NOT NULL AND d.RepresentativeClientId<>cp.ClientId AND r.RelationshipId IS NULL
        UNION ALL SELECT N''Карточка: связанный клиент не является ребёнком'',COUNT(*) FROM dbo.CardDetails cd JOIN dbo.Clients c ON c.ClientId=cd.RelatedChildClientId WHERE c.ClientType NOT IN (N''Child'',N''Ребёнок'')
        UNION ALL SELECT N''Подарок: клиент не является ребёнком'',COUNT(*) FROM dbo.GiftIssuances g JOIN dbo.Clients c ON c.ClientId=g.ClientId WHERE c.ClientType NOT IN (N''Child'',N''Ребёнок'')
        UNION ALL SELECT N''Подарок: статус не совпадает с подключением'',COUNT(*) FROM dbo.GiftIssuances g JOIN dbo.ClientProducts cp ON cp.ClientProductId=g.ClientProductId WHERE (g.Status IN (N''Issued'',N''Выдан'') AND (cp.Status NOT IN (N''Completed'',N''Завершён'',N''Завершен'',N''Завершена'',N''Завершено'') OR cp.ServiceStatus IS NULL OR cp.ServiceStatus NOT IN (N''Issued'',N''Выдан''))) OR (g.Status IN (N''Available'',N''Доступен'') AND (cp.Status NOT IN (N''Active'',N''Активен'') OR cp.ServiceStatus IS NULL OR cp.ServiceStatus NOT IN (N''Available'',N''Доступен''))) OR (g.Status IN (N''Assigned'',N''Назначен'') AND (cp.Status NOT IN (N''Active'',N''Активен'') OR cp.ServiceStatus IS NULL OR cp.ServiceStatus NOT IN (N''Assigned'',N''Назначен'')))
    ) checks WHERE checks.Issues>0 ORDER BY checks.CheckName');
END;
IF OBJECT_ID(N'dbo.AuditLogs',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.ClientProducts',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.Clients',N'U') IS NOT NULL
    EXEC(N'SELECT N''История подключений фикстур'' AS DemoFixture,COUNT(DISTINCT a.EntityId) AS [Rows],13 AS ExpectedMinimum FROM dbo.AuditLogs a JOIN dbo.ClientProducts cp ON a.EntityId=CONVERT(nvarchar(80),cp.ClientProductId) JOIN dbo.Clients c ON c.ClientId=cp.ClientId WHERE a.Entity=N''ClientProducts'' AND a.Action=N''ClientProductCreated'' AND c.LastName IN (N''ДемоРебёнок'',N''ДемоРодитель'')');
GO
IF OBJECT_ID(N'dbo.Roles',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.Users',N'U') IS NOT NULL
    EXEC(N'SELECT r.Code,r.Name,COUNT(u.Id) AS Users FROM dbo.Roles r LEFT JOIN dbo.Users u ON u.RoleId=r.Id GROUP BY r.Code,r.Name ORDER BY r.Code');
IF OBJECT_ID(N'dbo.Products',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.Components',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.Initiatives',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.Tasks',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.KPI',N'U') IS NOT NULL
    EXEC(N'SELECT p.Id,p.Name,p.Status,COUNT(DISTINCT c.Id) AS Components,COUNT(DISTINCT i.Id) AS Initiatives,COUNT(DISTINCT t.Id) AS Tasks,COUNT(DISTINCT k.Id) AS KPI FROM dbo.Products p LEFT JOIN dbo.Components c ON c.ProductId=p.Id LEFT JOIN dbo.Initiatives i ON i.ProductId=p.Id LEFT JOIN dbo.Tasks t ON t.ProductId=p.Id LEFT JOIN dbo.KPI k ON k.ProductId=p.Id GROUP BY p.Id,p.Name,p.Status');
IF OBJECT_ID(N'dbo.Users',N'U') IS NOT NULL
    EXEC(N'SELECT COUNT(*) AS PasswordHashesWithWrongLength FROM dbo.Users WHERE DATALENGTH(PasswordHash)<>32 OR DATALENGTH(PasswordSalt)<>16');
