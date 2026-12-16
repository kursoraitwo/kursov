SET NOCOUNT ON;
USE [ChildProductDB];
GO
DECLARE @Expected TABLE (Name sysname NOT NULL PRIMARY KEY);
INSERT @Expected(Name) VALUES (N'Roles'),(N'Users'),(N'Products'),(N'DictionaryItems'),(N'Components'),(N'Initiatives'),(N'Tasks'),(N'Risks'),(N'KPI'),(N'KPIValues'),(N'Documents'),(N'AuditLogs');

SELECT e.Name AS MissingTable
FROM @Expected e
WHERE NOT EXISTS (SELECT 1 FROM sys.tables t WHERE t.schema_id=SCHEMA_ID(N'dbo') AND t.name=e.Name)
ORDER BY e.Name;

SELECT t.name AS TableName FROM sys.tables t WHERE t.schema_id=SCHEMA_ID(N'dbo') AND t.is_ms_shipped=0 ORDER BY t.name;

DECLARE @counts nvarchar(max)=N'';
SELECT @counts=STRING_AGG(N'SELECT N'''+e.Name+N''' AS TableName, COUNT(*) AS [Rows] FROM dbo.'+QUOTENAME(e.Name),N' UNION ALL ')
FROM @Expected e
WHERE EXISTS (SELECT 1 FROM sys.tables t WHERE t.schema_id=SCHEMA_ID(N'dbo') AND t.name=e.Name);
IF @counts<>N'' EXEC(N'SELECT * FROM ('+@counts+N') counts ORDER BY TableName');
IF OBJECT_ID(N'dbo.DictionaryItems',N'U') IS NOT NULL
    EXEC(N'SELECT e.Category,e.Code AS MissingDictionaryCode FROM (VALUES (N''ComponentType'',N''Card''),(N''ComponentType'',N''Account''),(N''ComponentType'',N''Service''),(N''ComponentType'',N''Digital''),(N''Priority'',N''Low''),(N''Priority'',N''Medium''),(N''Priority'',N''High''),(N''RiskLevel'',N''Low''),(N''RiskLevel'',N''Medium''),(N''RiskLevel'',N''High''),(N''KpiUnit'',N''Count''),(N''KpiUnit'',N''Percent''),(N''KpiUnit'',N''Currency'')) e(Category,Code) WHERE NOT EXISTS (SELECT 1 FROM dbo.DictionaryItems d WHERE d.Category=e.Category AND d.Code=e.Code) ORDER BY e.Category,e.Code');
GO
IF OBJECT_ID(N'dbo.Roles',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.Users',N'U') IS NOT NULL
    EXEC(N'SELECT r.Code,r.Name,COUNT(u.Id) AS Users FROM dbo.Roles r LEFT JOIN dbo.Users u ON u.RoleId=r.Id GROUP BY r.Code,r.Name ORDER BY r.Code');
IF OBJECT_ID(N'dbo.Products',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.Components',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.Initiatives',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.Tasks',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.KPI',N'U') IS NOT NULL
    EXEC(N'SELECT p.Id,p.Name,p.Status,COUNT(DISTINCT c.Id) AS Components,COUNT(DISTINCT i.Id) AS Initiatives,COUNT(DISTINCT t.Id) AS Tasks,COUNT(DISTINCT k.Id) AS KPI FROM dbo.Products p LEFT JOIN dbo.Components c ON c.ProductId=p.Id LEFT JOIN dbo.Initiatives i ON i.ProductId=p.Id LEFT JOIN dbo.Tasks t ON t.ProductId=p.Id LEFT JOIN dbo.KPI k ON k.ProductId=p.Id GROUP BY p.Id,p.Name,p.Status');
IF OBJECT_ID(N'dbo.Users',N'U') IS NOT NULL
    EXEC(N'SELECT COUNT(*) AS PasswordHashesWithWrongLength FROM dbo.Users WHERE DATALENGTH(PasswordHash)<>32 OR DATALENGTH(PasswordSalt)<>16');
