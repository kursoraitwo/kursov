SET NOCOUNT ON;
USE [ChildProductDB];
GO
SELECT name AS TableName FROM sys.tables WHERE is_ms_shipped=0 ORDER BY name;
SELECT r.Code, r.Name, COUNT(u.Id) AS Users FROM dbo.Roles r LEFT JOIN dbo.Users u ON u.RoleId=r.Id GROUP BY r.Code,r.Name ORDER BY r.Code;
SELECT p.Id,p.Name,p.Status,COUNT(DISTINCT c.Id) AS Components,COUNT(DISTINCT i.Id) AS Initiatives,COUNT(DISTINCT t.Id) AS Tasks,COUNT(DISTINCT k.Id) AS KPI FROM dbo.Products p LEFT JOIN dbo.Components c ON c.ProductId=p.Id LEFT JOIN dbo.Initiatives i ON i.ProductId=p.Id LEFT JOIN dbo.Tasks t ON t.ProductId=p.Id LEFT JOIN dbo.KPI k ON k.ProductId=p.Id GROUP BY p.Id,p.Name,p.Status;
SELECT COUNT(*) AS KPIValues FROM dbo.KPIValues;
SELECT COUNT(*) AS AuditLogs FROM dbo.AuditLogs;
SELECT COUNT(*) AS PasswordHashesWithWrongLength FROM dbo.Users WHERE DATALENGTH(PasswordHash)<>32 OR DATALENGTH(PasswordSalt)<>16;
