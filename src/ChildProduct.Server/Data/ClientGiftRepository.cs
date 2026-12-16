using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.Data.SqlClient;

namespace ChildProduct.Server.Data;

public sealed partial class SqlRepository
{
    private const string GiftCatalogSelect="SELECT GiftId,Name,AgeCategory,MinAge,MaxAge,IsActive FROM dbo.GiftCatalog";
    private const string GiftIssuanceSelect="SELECT g.GiftIssuanceId,g.ClientId,c.LastName+N' '+c.FirstName AS ClientName,g.ClientProductId,g.GiftId,g.GiftName,g.AgeCategory,g.GiftDate,g.IssuedByUserId,u.FullName AS IssuedByName,g.Status,g.CreatedAt,g.UpdatedAt FROM dbo.GiftIssuances g JOIN dbo.Clients c ON c.ClientId=g.ClientId LEFT JOIN dbo.Users u ON u.Id=g.IssuedByUserId";

    private static GiftCatalogDto MapGiftCatalog(SqlDataReader r) => new() { GiftId=I(r,"GiftId"),Name=S(r,"Name"),AgeCategory=S(r,"AgeCategory"),MinAge=I(r,"MinAge"),MaxAge=I(r,"MaxAge"),IsActive=B(r,"IsActive") };
    private static GiftIssuanceDto MapGiftIssuance(SqlDataReader r) => new() { GiftIssuanceId=I(r,"GiftIssuanceId"),ClientId=I(r,"ClientId"),ClientName=S(r,"ClientName"),ClientProductId=I(r,"ClientProductId"),GiftId=I(r,"GiftId"),GiftName=S(r,"GiftName"),AgeCategory=S(r,"AgeCategory"),GiftDate=NDate(r,"GiftDate"),IssuedByUserId=NI(r,"IssuedByUserId"),IssuedByName=NS(r,"IssuedByName"),Status=ClientCodes.Status(S(r,"Status")),CreatedAt=DT(r,"CreatedAt"),UpdatedAt=DT(r,"UpdatedAt") };

    public Task<IReadOnlyList<GiftCatalogDto>> GiftCatalog(bool? active,CancellationToken ct) => Query(GiftCatalogSelect+" WHERE (@Active IS NULL OR IsActive=@Active) ORDER BY Name",MapGiftCatalog,ct,("@Active",active));
    public Task<GiftCatalogDto?> GiftCatalogItem(int id,CancellationToken ct) => One(GiftCatalogSelect+" WHERE GiftId=@Id",MapGiftCatalog,ct,("@Id",id));

    public async Task<int> CreateGiftCatalog(GiftCatalogSave m,int actor,CancellationToken ct)
    {
        NormalizeGiftCatalog(m); DomainException.Validate(ClientValidation.GiftCatalog(m));
        return await Write(async (c,tx) =>
        {
            if (await Scalar(c,tx,"SELECT COUNT(*) FROM dbo.GiftCatalog WHERE Name=@Name",ct,("@Name",m.Name)) is int n && n>0) throw DomainException.Conflict("Подарок с таким названием уже существует.");
            int id=await Insert(c,tx,"INSERT dbo.GiftCatalog(Name,AgeCategory,MinAge,MaxAge,IsActive) VALUES(@Name,@AgeCategory,@Min,@Max,@Active)",ct,("@Name",m.Name),("@AgeCategory",m.AgeCategory),("@Min",m.MinAge),("@Max",m.MaxAge),("@Active",m.IsActive));
            await Audit(c,tx,actor,"GiftCatalogCreated","GiftCatalog",id.ToString(),new { IsActive=m.IsActive },ct); return id;
        },ct);
    }

    public async Task UpdateGiftCatalog(int id,GiftCatalogSave m,int actor,CancellationToken ct)
    {
        NormalizeGiftCatalog(m); DomainException.Validate(ClientValidation.GiftCatalog(m));
        await Write(async (c,tx) =>
        {
            if (await One(c,tx,GiftCatalogSelect+" WHERE GiftId=@Id",MapGiftCatalog,ct,("@Id",id)) is null) throw DomainException.NotFound("Подарок");
            if (await Scalar(c,tx,"SELECT COUNT(*) FROM dbo.GiftCatalog WHERE Name=@Name AND GiftId<>@Id",ct,("@Name",m.Name),("@Id",id)) is int n && n>0) throw DomainException.Conflict("Подарок с таким названием уже существует.");
            await Execute(c,tx,"UPDATE dbo.GiftCatalog SET Name=@Name,AgeCategory=@AgeCategory,MinAge=@Min,MaxAge=@Max,IsActive=@Active,UpdatedAt=SYSUTCDATETIME() WHERE GiftId=@Id",ct,("@Id",id),("@Name",m.Name),("@AgeCategory",m.AgeCategory),("@Min",m.MinAge),("@Max",m.MaxAge),("@Active",m.IsActive));
            await Audit(c,tx,actor,"GiftCatalogUpdated","GiftCatalog",id.ToString(),new { IsActive=m.IsActive },ct); return true;
        },ct);
    }

    public Task<IReadOnlyList<GiftIssuanceDto>> GiftIssuances(int? clientId,string? status,CancellationToken ct)
    {
        string? normalized=string.IsNullOrWhiteSpace(status) ? null : ClientCodes.Status(status);
        if (normalized is not null && !ClientCodes.GiftStatuses.Contains(normalized)) throw new DomainException(400,"Недопустимый статус подарка.");
        return Query(GiftIssuanceSelect+" WHERE (@Client IS NULL OR g.ClientId=@Client) AND (@Status IS NULL OR g.Status=@Status OR (@Status=N'Assigned' AND g.Status=N'Назначен') OR (@Status=N'Issued' AND g.Status=N'Выдан') OR (@Status=N'Available' AND g.Status=N'Доступен')) ORDER BY g.CreatedAt DESC,g.GiftIssuanceId DESC",MapGiftIssuance,ct,("@Client",clientId),("@Status",normalized));
    }
    public Task<GiftIssuanceDto?> GiftIssuance(int id,CancellationToken ct) => One(GiftIssuanceSelect+" WHERE g.GiftIssuanceId=@Id",MapGiftIssuance,ct,("@Id",id));

    public async Task<int> AssignGift(GiftIssuanceSave m,int actor,CancellationToken ct)
    {
        m.Status=ClientCodes.Status(m.Status); if (m.Status==ClientCodes.Issued && m.GiftDate is null) m.GiftDate=DateOnly.FromDateTime(DateTime.UtcNow); DomainException.Validate(ClientValidation.Gift(m));
        return await Write(async (c,tx) =>
        {
            var client=await RequireClient(c,tx,m.ClientId,ct); if (client.ClientType!=ClientCodes.Child) throw DomainException.Conflict("Подарок назначается ребёнку."); if (client.Status!=ClientCodes.Active) throw DomainException.Conflict("Нельзя назначить подарок неактивному клиенту.");
            var gift=await One(c,tx,GiftCatalogSelect+" WHERE GiftId=@Id",MapGiftCatalog,ct,("@Id",m.GiftId)) ?? throw DomainException.NotFound("Подарок"); if (!gift.IsActive) throw DomainException.Conflict("Подарок недоступен.");
            int age=ClientValidation.Age(client.BirthDate,m.GiftDate ?? DateOnly.FromDateTime(DateTime.UtcNow)); if (age<gift.MinAge || age>gift.MaxAge) throw DomainException.Conflict($"Подарок предназначен для возраста {gift.MinAge}–{gift.MaxAge}; возраст ребёнка — {age}.");
            var component=await One(c,tx,"SELECT c.Id FROM dbo.Components c JOIN dbo.Products p ON p.Id=c.ProductId JOIN dbo.ComponentServiceSettings s ON s.ComponentId=c.Id WHERE p.Name=N'Детский' AND s.ServiceCategory=N'Gift' AND c.Status=N'Active' ORDER BY CASE WHEN s.ServiceCode=N'GiftProgram' THEN 0 ELSE 1 END,c.Id",r=>new { Id=I(r,"Id") },ct) ?? throw DomainException.Conflict("Компонент программы подарков недоступен. Проверьте настройки компонента и выполните миграцию.");
            DateOnly start=m.GiftDate ?? DateOnly.FromDateTime(DateTime.UtcNow); string general=m.Status==ClientCodes.Issued ? ClientCodes.Completed : ClientCodes.Active;
            int productId=await Insert(c,tx,"INSERT dbo.ClientProducts(ClientId,ComponentId,StartDate,EndDate,Status,ServiceStatus,CreatedByUserId) VALUES(@Client,@Component,@Start,@End,@Status,@ServiceStatus,@Actor)",ct,("@Client",m.ClientId),("@Component",component.Id),("@Start",start),("@End",m.Status==ClientCodes.Issued ? m.GiftDate : null),("@Status",general),("@ServiceStatus",m.Status),("@Actor",actor));
            int id=await Insert(c,tx,"INSERT dbo.GiftIssuances(ClientId,ClientProductId,GiftId,GiftName,AgeCategory,GiftDate,IssuedByUserId,Status) VALUES(@Client,@ClientProduct,@Gift,@Name,@AgeCategory,@GiftDate,@User,@Status)",ct,("@Client",m.ClientId),("@ClientProduct",productId),("@Gift",gift.GiftId),("@Name",gift.Name),("@AgeCategory",gift.AgeCategory),("@GiftDate",m.GiftDate),("@User",m.Status==ClientCodes.Issued ? actor : null),("@Status",m.Status));
            await Audit(c,tx,actor,"ClientProductCreated","ClientProducts",productId.ToString(),new { ClientId=m.ClientId,ComponentId=component.Id,Status=general,ServiceStatus=m.Status },ct);
            await Audit(c,tx,actor,m.Status==ClientCodes.Issued ? "ClientGiftIssued" : "ClientGiftAssigned","GiftIssuances",id.ToString(),new { ClientId=m.ClientId,GiftId=m.GiftId,Status=m.Status,GiftDate=m.GiftDate },ct); return id;
        },ct);
    }

    public async Task UpdateGiftStatus(int id,GiftStatusRequest m,int actor,CancellationToken ct)
    {
        m.Status=ClientCodes.Status(m.Status); bool dateMissing=m.GiftDate is null;
        await Write(async (c,tx) =>
        {
            var old=await One(c,tx,GiftIssuanceSelect+" WHERE g.GiftIssuanceId=@Id",MapGiftIssuance,ct,("@Id",id)); if (old is null) throw DomainException.NotFound("Выдача подарка");
            if (old.Status==ClientCodes.Issued && m.Status!=ClientCodes.Issued) throw DomainException.Conflict("Выданный подарок нельзя вернуть в статус назначения; история сохраняется.");
            if (m.Status==ClientCodes.Issued && dateMissing) m.GiftDate=old.Status==ClientCodes.Issued ? old.GiftDate : DateOnly.FromDateTime(DateTime.UtcNow);
            DomainException.Validate(ClientValidation.GiftStatus(m));
            if (m.Status==ClientCodes.Issued && m.GiftDate is { } date) { var client=await RequireClient(c,tx,old.ClientId,ct); var gift=await One(c,tx,GiftCatalogSelect+" WHERE GiftId=@Id",MapGiftCatalog,ct,("@Id",old.GiftId)) ?? throw DomainException.NotFound("Подарок"); int age=ClientValidation.Age(client.BirthDate,date); if (age<gift.MinAge || age>gift.MaxAge) throw DomainException.Conflict($"Возраст ребёнка на дату выдачи ({age}) не соответствует категории подарка."); }
            await Execute(c,tx,"UPDATE dbo.GiftIssuances SET Status=@Status,GiftDate=@GiftDate,IssuedByUserId=@User,UpdatedAt=SYSUTCDATETIME() WHERE GiftIssuanceId=@Id",ct,("@Id",id),("@Status",m.Status),("@GiftDate",m.GiftDate),("@User",m.Status==ClientCodes.Issued ? actor : null));
            string general=m.Status==ClientCodes.Issued ? ClientCodes.Completed : ClientCodes.Active;
            await Execute(c,tx,"UPDATE dbo.ClientProducts SET Status=@Status,ServiceStatus=@ServiceStatus,EndDate=@End,UpdatedAt=SYSUTCDATETIME() WHERE ClientProductId=@ClientProduct",ct,("@ClientProduct",old.ClientProductId),("@Status",general),("@ServiceStatus",m.Status),("@End",m.GiftDate));
            await Audit(c,tx,actor,"ClientProductStatusChanged","ClientProducts",old.ClientProductId.ToString(),new { PreviousStatus=old.Status,Status=general,ServiceStatus=m.Status },ct);
            await Audit(c,tx,actor,m.Status==ClientCodes.Issued ? "ClientGiftIssued" : "ClientGiftStatusChanged","GiftIssuances",id.ToString(),new { PreviousStatus=old.Status,Status=m.Status,GiftDate=m.GiftDate },ct); return true;
        },ct);
    }

    private static void NormalizeGiftCatalog(GiftCatalogSave m) { m.Name=m.Name?.Trim() ?? ""; m.AgeCategory=m.AgeCategory?.Trim() ?? ""; }
}
