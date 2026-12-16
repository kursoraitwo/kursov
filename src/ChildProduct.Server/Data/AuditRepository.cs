using ChildProduct.Shared;
using Microsoft.Data.SqlClient;

namespace ChildProduct.Server.Data;

public sealed partial class SqlRepository
{
    private static AuditDto MapAudit(SqlDataReader r) => new() { Id=L(r,"Id"),UserId=NI(r,"UserId"),UserName=NS(r,"UserName"),Login=NS(r,"Login"),Action=S(r,"Action"),Entity=S(r,"Entity"),EntityId=NS(r,"EntityId"),Details=S(r,"Details"),CreatedAt=DT(r,"CreatedAt") };

    public Task<IReadOnlyList<AuditDto>> AuditLogs(string? search, string? action, DateOnly? from, DateOnly? to, CancellationToken ct) => Query("SELECT TOP (1000) a.Id,a.UserId,u.FullName AS UserName,u.Login,a.Action,a.Entity,a.EntityId,a.Details,a.CreatedAt FROM dbo.AuditLogs a LEFT JOIN dbo.Users u ON u.Id=a.UserId WHERE (@Search IS NULL OR CHARINDEX(@Search,a.Action)>0 OR CHARINDEX(@Search,a.Entity)>0 OR CHARINDEX(@Search,a.Details)>0 OR CHARINDEX(@Search,u.Login)>0 OR CHARINDEX(@Search,u.FullName)>0) AND (@Action IS NULL OR a.Action=@Action) AND (@From IS NULL OR a.CreatedAt>=@From) AND (@To IS NULL OR a.CreatedAt<DATEADD(day,1,@To)) ORDER BY a.CreatedAt DESC,a.Id DESC",MapAudit,ct,("@Search",search),("@Action",action),("@From",from),("@To",to));
}
