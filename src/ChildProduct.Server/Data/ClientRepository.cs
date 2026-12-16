using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.Data.SqlClient;

namespace ChildProduct.Server.Data;

public sealed partial class SqlRepository
{
    private const string ClientSelect="SELECT c.ClientId,c.LastName,c.FirstName,c.BirthDate,c.ClientType,c.Phone,c.Status,c.CreatedAt,c.UpdatedAt FROM dbo.Clients c";
    private const string RelationshipSelect="SELECT r.RelationshipId,r.ChildClientId,c.LastName+N' '+c.FirstName AS ChildName,r.ParentClientId,p.LastName+N' '+p.FirstName AS ParentName,r.RelationshipType,r.IsLegalRepresentative,r.CreatedAt FROM dbo.ClientRelationships r JOIN dbo.Clients c ON c.ClientId=r.ChildClientId JOIN dbo.Clients p ON p.ClientId=r.ParentClientId";

    private static ClientDto MapClient(SqlDataReader r) => new() { ClientId=I(r,"ClientId"),LastName=S(r,"LastName"),FirstName=S(r,"FirstName"),BirthDate=D(r,"BirthDate"),ClientType=ClientCodes.Type(S(r,"ClientType")),Phone=NS(r,"Phone"),Status=ClientCodes.Status(S(r,"Status")),CreatedAt=DT(r,"CreatedAt"),UpdatedAt=DT(r,"UpdatedAt") };
    private static ClientRelationshipDto MapRelationship(SqlDataReader r) => new() { RelationshipId=I(r,"RelationshipId"),ChildClientId=I(r,"ChildClientId"),ChildName=S(r,"ChildName"),ParentClientId=I(r,"ParentClientId"),ParentName=S(r,"ParentName"),RelationshipType=ClientCodes.Relationship(S(r,"RelationshipType")),IsLegalRepresentative=B(r,"IsLegalRepresentative"),CreatedAt=DT(r,"CreatedAt") };

    public Task<IReadOnlyList<ClientDto>> Clients(string? search,string? type,string? status,CancellationToken ct)
    {
        string? normalizedType=string.IsNullOrWhiteSpace(type) ? null : ClientCodes.Type(type), normalizedStatus=string.IsNullOrWhiteSpace(status) ? null : ClientCodes.Status(status);
        if (normalizedType is not null && !ClientCodes.ClientTypes.Contains(normalizedType)) throw new DomainException(400,"Недопустимый тип клиента.");
        if (normalizedStatus is not null && !ClientCodes.ClientStatuses.Contains(normalizedStatus)) throw new DomainException(400,"Недопустимый статус клиента.");
        return Query(ClientSelect+" WHERE (@Search IS NULL OR CHARINDEX(@Search,c.LastName)>0 OR CHARINDEX(@Search,c.FirstName)>0 OR CHARINDEX(@Search,c.LastName+N' '+c.FirstName)>0 OR CHARINDEX(@Search,c.FirstName+N' '+c.LastName)>0) AND (@Type IS NULL OR c.ClientType=@Type OR (@Type=N'Child' AND c.ClientType=N'Ребёнок') OR (@Type=N'Parent' AND c.ClientType=N'Родитель')) AND (@Status IS NULL OR c.Status=@Status OR (@Status=N'Active' AND c.Status=N'Активный') OR (@Status=N'Inactive' AND c.Status=N'Неактивный')) ORDER BY c.LastName,c.FirstName,c.ClientId",MapClient,ct,("@Search",search),("@Type",normalizedType),("@Status",normalizedStatus));
    }

    public Task<ClientDto?> Client(int id,CancellationToken ct) => One(ClientSelect+" WHERE c.ClientId=@Id",MapClient,ct,("@Id",id));

    public async Task<int> CreateClient(ClientSave m,int actor,CancellationToken ct)
    {
        NormalizeClient(m); DomainException.Validate(ClientValidation.Client(m));
        return await Write(async (c,tx) =>
        {
            int id=await Insert(c,tx,"INSERT dbo.Clients(LastName,FirstName,BirthDate,ClientType,Phone,Status) VALUES(@Last,@First,@Birth,@Type,@Phone,@Status)",ct,("@Last",m.LastName.Trim()),("@First",m.FirstName.Trim()),("@Birth",m.BirthDate),("@Type",m.ClientType),("@Phone",string.IsNullOrWhiteSpace(m.Phone) ? null : m.Phone.Trim()),("@Status",m.Status));
            await Audit(c,tx,actor,"ClientCreated","Clients",id.ToString(),new { ClientType=m.ClientType,Status=m.Status },ct); return id;
        },ct);
    }

    public async Task UpdateClient(int id,ClientSave m,int actor,CancellationToken ct)
    {
        NormalizeClient(m); DomainException.Validate(ClientValidation.Client(m));
        await Write(async (c,tx) =>
        {
            ClientDto? old=await One(c,tx,ClientSelect+" WHERE c.ClientId=@Id",MapClient,ct,("@Id",id));
            if (old is null) throw DomainException.NotFound("Клиент");
            if (old.ClientType!=m.ClientType && await ClientHasDependencies(c,tx,id,ct)) throw DomainException.Conflict("Нельзя изменить тип клиента с историей связей или подключений; создайте новую запись.");
            await Execute(c,tx,"UPDATE dbo.Clients SET LastName=@Last,FirstName=@First,BirthDate=@Birth,ClientType=@Type,Phone=@Phone,Status=@Status,UpdatedAt=SYSUTCDATETIME() WHERE ClientId=@Id",ct,("@Id",id),("@Last",m.LastName.Trim()),("@First",m.FirstName.Trim()),("@Birth",m.BirthDate),("@Type",m.ClientType),("@Phone",string.IsNullOrWhiteSpace(m.Phone) ? null : m.Phone.Trim()),("@Status",m.Status));
            await Audit(c,tx,actor,"ClientUpdated","Clients",id.ToString(),new { ClientType=m.ClientType,Status=m.Status },ct); return true;
        },ct);
    }

    public async Task UpdateClientStatus(int id,ClientStatusRequest m,int actor,CancellationToken ct)
    {
        m.Status=ClientCodes.Status(m.Status); DomainException.Validate(ClientValidation.ClientStatus(m));
        await Write(async (c,tx) =>
        {
            var old=await One(c,tx,"SELECT Status FROM dbo.Clients WITH (UPDLOCK,HOLDLOCK) WHERE ClientId=@Id",r=>ClientCodes.Status(S(r,"Status")),ct,("@Id",id));
            if (old is null) throw DomainException.NotFound("Клиент");
            await Execute(c,tx,"UPDATE dbo.Clients SET Status=@Status,UpdatedAt=SYSUTCDATETIME() WHERE ClientId=@Id",ct,("@Id",id),("@Status",m.Status));
            await Audit(c,tx,actor,"ClientStatusChanged","Clients",id.ToString(),new { PreviousStatus=old,Status=m.Status },ct); return true;
        },ct);
    }

    public Task<IReadOnlyList<ClientRelationshipDto>> ClientRelationships(int clientId,CancellationToken ct) => Query(RelationshipSelect+" WHERE r.ChildClientId=@Client OR r.ParentClientId=@Client ORDER BY r.CreatedAt DESC,r.RelationshipId DESC",MapRelationship,ct,("@Client",clientId));

    public async Task<int> CreateClientRelationship(ClientRelationshipSave m,int actor,CancellationToken ct)
    {
        m.RelationshipType=ClientCodes.Relationship(m.RelationshipType); DomainException.Validate(ClientValidation.Relationship(m));
        return await Write(async (c,tx) =>
        {
            ClientDto child=await RequireClient(c,tx,m.ChildClientId,ct), parent=await RequireClient(c,tx,m.ParentClientId,ct);
            if (child.ClientType!=ClientCodes.Child || parent.ClientType!=ClientCodes.Parent) throw DomainException.Conflict("Связь допускается только между ребёнком и родителем (законным представителем).");
            if (child.Status!=ClientCodes.Active || parent.Status!=ClientCodes.Active) throw DomainException.Conflict("Нельзя создавать связь с неактивным клиентом.");
            if (await Scalar(c,tx,"SELECT COUNT(*) FROM dbo.ClientRelationships WHERE ChildClientId=@Child AND ParentClientId=@Parent",ct,("@Child",m.ChildClientId),("@Parent",m.ParentClientId)) is int n && n>0) throw DomainException.Conflict("Такая связь уже существует.");
            int id=await Insert(c,tx,"INSERT dbo.ClientRelationships(ChildClientId,ParentClientId,RelationshipType,IsLegalRepresentative) VALUES(@Child,@Parent,@Type,@Legal)",ct,("@Child",m.ChildClientId),("@Parent",m.ParentClientId),("@Type",m.RelationshipType),("@Legal",m.IsLegalRepresentative));
            await Audit(c,tx,actor,"ClientRelationshipCreated","ClientRelationships",id.ToString(),new { ChildClientId=m.ChildClientId,ParentClientId=m.ParentClientId,RelationshipType=m.RelationshipType,IsLegalRepresentative=m.IsLegalRepresentative },ct); return id;
        },ct);
    }

    public async Task DeleteClientRelationship(int id,int actor,CancellationToken ct)
    {
        await Write(async (c,tx) =>
        {
            var old=await One(c,tx,RelationshipSelect+" WHERE r.RelationshipId=@Id",MapRelationship,ct,("@Id",id));
            if (old is null) throw DomainException.NotFound("Связь клиента");
            object? used=await Scalar(c,tx,"SELECT (SELECT COUNT(*) FROM dbo.CardDetails cd JOIN dbo.ClientProducts cp ON cp.ClientProductId=cd.ClientProductId WHERE cd.RelatedChildClientId=@Child AND cd.RelatedParentClientId=@Parent AND cp.Status NOT IN (N'Completed',N'Завершён',N'Завершен',N'Завершена',N'Завершено'))+(SELECT COUNT(*) FROM dbo.DepositDetails d JOIN dbo.ClientProducts cp ON cp.ClientProductId=d.ClientProductId WHERE cp.ClientId=@Child AND d.RepresentativeClientId=@Parent AND cp.Status NOT IN (N'Completed',N'Завершён',N'Завершен',N'Завершена',N'Завершено'))+(SELECT COUNT(*) FROM dbo.InsuranceDetails i JOIN dbo.ClientProducts cp ON cp.ClientProductId=i.ClientProductId WHERE cp.ClientId=@Child AND i.RepresentativeClientId=@Parent AND cp.Status NOT IN (N'Completed',N'Завершён',N'Завершен',N'Завершена',N'Завершено'))",ct,("@Child",old.ChildClientId),("@Parent",old.ParentClientId));
            if (used is int count && count>0) throw DomainException.Conflict("Нельзя удалить связь: представитель указан в действующей или приостановленной услуге. Сначала завершите соответствующие подключения.");
            await Execute(c,tx,"DELETE dbo.ClientRelationships WHERE RelationshipId=@Id",ct,("@Id",id));
            await Audit(c,tx,actor,"ClientRelationshipDeleted","ClientRelationships",id.ToString(),new { ChildClientId=old.ChildClientId,ParentClientId=old.ParentClientId,RelationshipType=old.RelationshipType },ct); return true;
        },ct);
    }

    public Task<IReadOnlyList<ClientDto>> ComponentClients(int componentId,CancellationToken ct) => Query("SELECT c.ClientId,c.LastName,c.FirstName,c.BirthDate,c.ClientType,c.Phone,c.Status,c.CreatedAt,c.UpdatedAt FROM dbo.Clients c WHERE c.ClientId IN (SELECT cp.ClientId FROM dbo.ClientProducts cp WHERE cp.ComponentId=@Component UNION SELECT cd.RelatedChildClientId FROM dbo.ClientProducts cp JOIN dbo.CardDetails cd ON cd.ClientProductId=cp.ClientProductId WHERE cp.ComponentId=@Component UNION SELECT cd.RelatedParentClientId FROM dbo.ClientProducts cp JOIN dbo.CardDetails cd ON cd.ClientProductId=cp.ClientProductId WHERE cp.ComponentId=@Component AND cd.RelatedParentClientId IS NOT NULL UNION SELECT d.RepresentativeClientId FROM dbo.ClientProducts cp JOIN dbo.DepositDetails d ON d.ClientProductId=cp.ClientProductId WHERE cp.ComponentId=@Component AND d.RepresentativeClientId IS NOT NULL UNION SELECT i.RepresentativeClientId FROM dbo.ClientProducts cp JOIN dbo.InsuranceDetails i ON i.ClientProductId=cp.ClientProductId WHERE cp.ComponentId=@Component) ORDER BY c.LastName,c.FirstName,c.ClientId",MapClient,ct,("@Component",componentId));

    private static void NormalizeClient(ClientSave m) { m.LastName=m.LastName?.Trim() ?? ""; m.FirstName=m.FirstName?.Trim() ?? ""; m.ClientType=ClientCodes.Type(m.ClientType); m.Status=ClientCodes.Status(m.Status); m.Phone=string.IsNullOrWhiteSpace(m.Phone) ? null : m.Phone.Trim(); }

    private static async Task<ClientDto> RequireClient(SqlConnection c,SqlTransaction? tx,int id,CancellationToken ct)
    {
        return await One(c,tx,ClientSelect+" WHERE c.ClientId=@Id",MapClient,ct,("@Id",id)) ?? throw DomainException.NotFound("Клиент");
    }

    private static async Task<bool> ClientHasDependencies(SqlConnection c,SqlTransaction tx,int id,CancellationToken ct)
    {
        object? used=await Scalar(c,tx,"SELECT (SELECT COUNT(*) FROM dbo.ClientRelationships WHERE ChildClientId=@Id OR ParentClientId=@Id)+(SELECT COUNT(*) FROM dbo.ClientProducts WHERE ClientId=@Id)+(SELECT COUNT(*) FROM dbo.CardDetails WHERE CardholderClientId=@Id OR RelatedChildClientId=@Id OR RelatedParentClientId=@Id)+(SELECT COUNT(*) FROM dbo.DepositDetails WHERE RepresentativeClientId=@Id)+(SELECT COUNT(*) FROM dbo.InsuranceDetails WHERE RepresentativeClientId=@Id)+(SELECT COUNT(*) FROM dbo.GiftIssuances WHERE ClientId=@Id)",ct,("@Id",id));
        return used is int n && n>0;
    }

    private static async Task EnsureClientRelationship(SqlConnection c,SqlTransaction tx,int child,int parent,CancellationToken ct)
    {
        if (await Scalar(c,tx,"SELECT COUNT(*) FROM dbo.ClientRelationships WHERE ChildClientId=@Child AND ParentClientId=@Parent",ct,("@Child",child),("@Parent",parent)) is not int n || n==0) throw DomainException.Conflict("Указанный представитель не связан с выбранным ребёнком.");
    }
}
