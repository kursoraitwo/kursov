using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.Data.SqlClient;

namespace ChildProduct.Server.Data;

public sealed partial class SqlRepository
{
    private const string ProductSelect = "SELECT p.Id,p.Name,p.Description,p.TargetAudience,p.Status,p.OwnerId,u.FullName AS OwnerName,p.CreatedAt,p.UpdatedAt FROM dbo.Products p LEFT JOIN dbo.Users u ON u.Id=p.OwnerId";
    private const string ComponentSelect = "SELECT c.Id,c.ProductId,p.Name AS ProductName,c.Name,c.Type,COALESCE(d.Name,c.Type) AS TypeName,c.Description,c.Status,c.CreatedAt,c.UpdatedAt FROM dbo.Components c JOIN dbo.Products p ON p.Id=c.ProductId LEFT JOIN dbo.DictionaryItems d ON d.Category=N'ComponentType' AND d.Code COLLATE DATABASE_DEFAULT=c.Type";
    private const string DictionarySelect = "SELECT Id,Category,Code,Name,SortOrder,IsActive FROM dbo.DictionaryItems";

    private static ProductDto MapProduct(SqlDataReader r) => new() { Id=I(r,"Id"),Name=S(r,"Name"),Description=S(r,"Description"),TargetAudience=S(r,"TargetAudience"),Status=S(r,"Status"),OwnerId=NI(r,"OwnerId"),OwnerName=NS(r,"OwnerName"),CreatedAt=DT(r,"CreatedAt"),UpdatedAt=DT(r,"UpdatedAt") };
    private static ComponentDto MapComponent(SqlDataReader r) => new() { Id=I(r,"Id"),ProductId=I(r,"ProductId"),ProductName=S(r,"ProductName"),Name=S(r,"Name"),Type=S(r,"Type"),TypeName=S(r,"TypeName"),Description=S(r,"Description"),Status=S(r,"Status"),CreatedAt=DT(r,"CreatedAt"),UpdatedAt=DT(r,"UpdatedAt") };
    private static DictionaryItemDto MapDictionary(SqlDataReader r) => new() { Id=I(r,"Id"),Category=S(r,"Category"),Code=S(r,"Code"),Name=S(r,"Name"),SortOrder=I(r,"SortOrder"),IsActive=B(r,"IsActive") };

    public Task<IReadOnlyList<ProductDto>> Products(string? search, string? status, CancellationToken ct) => Query(ProductSelect + " WHERE (@Search IS NULL OR CHARINDEX(@Search,p.Name)>0 OR CHARINDEX(@Search,p.Description)>0) AND (@Status IS NULL OR p.Status=@Status) ORDER BY p.Name",MapProduct,ct,("@Search",search),("@Status",status));
    public Task<ProductDto?> Product(int id, CancellationToken ct) => One(ProductSelect + " WHERE p.Id=@Id",MapProduct,ct,("@Id",id));

    public async Task<int> CreateProduct(ProductSave m, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.Product(m));
        return await Write(async (c,tx) =>
        {
            await EnsureUser(c,tx,m.OwnerId,ct);
            int id = await Insert(c,tx,"INSERT dbo.Products(Name,Description,TargetAudience,Status,OwnerId) VALUES(@Name,@Description,@Audience,@Status,@Owner)",ct,("@Name",m.Name.Trim()),("@Description",m.Description ?? ""),("@Audience",m.TargetAudience ?? ""),("@Status",m.Status),("@Owner",m.OwnerId));
            await Audit(c,tx,actor,"ProductCreated","Products",id.ToString(),new { m.Name,m.Status },ct);
            return id;
        },ct);
    }

    public async Task UpdateProduct(int id, ProductSave m, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.Product(m));
        await Write(async (c,tx) =>
        {
            ProductDto? old = await One(c,tx,ProductSelect + " WHERE p.Id=@Id",MapProduct,ct,("@Id",id));
            if (old is null) throw DomainException.NotFound("Продукт");
            await EnsureUser(c,tx,m.OwnerId,ct,old.OwnerId);
            await Execute(c,tx,"UPDATE dbo.Products SET Name=@Name,Description=@Description,TargetAudience=@Audience,Status=@Status,OwnerId=@Owner,UpdatedAt=SYSUTCDATETIME() WHERE Id=@Id",ct,("@Id",id),("@Name",m.Name.Trim()),("@Description",m.Description ?? ""),("@Audience",m.TargetAudience ?? ""),("@Status",m.Status),("@Owner",m.OwnerId));
            await Audit(c,tx,actor,"ProductUpdated","Products",id.ToString(),new { m.Name,m.Status },ct);
            return true;
        },ct);
    }

    public async Task DeleteProduct(int id, int actor, CancellationToken ct)
    {
        await Write(async (c,tx) =>
        {
            if (await Execute(c,tx,"DELETE dbo.Products WHERE Id=@Id",ct,("@Id",id)) == 0) throw DomainException.NotFound("Продукт");
            await Audit(c,tx,actor,"ProductDeleted","Products",id.ToString(),null,ct);
            return true;
        },ct);
    }

    public Task<IReadOnlyList<ComponentDto>> Components(int? productId, string? search, string? status, CancellationToken ct) => Query(ComponentSelect + " WHERE (@Product IS NULL OR c.ProductId=@Product) AND (@Search IS NULL OR CHARINDEX(@Search,c.Name)>0 OR CHARINDEX(@Search,c.Description)>0) AND (@Status IS NULL OR c.Status=@Status) ORDER BY p.Name,c.Name",MapComponent,ct,("@Product",productId),("@Search",search),("@Status",status));
    public Task<ComponentDto?> Component(int id, CancellationToken ct) => One(ComponentSelect + " WHERE c.Id=@Id",MapComponent,ct,("@Id",id));

    public async Task<int> CreateComponent(ComponentSave m, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.Component(m));
        return await Write(async (c,tx) =>
        {
            await EnsureProduct(c,tx,m.ProductId,ct);
            await EnsureDictionary(c,tx,DictionaryCodes.ComponentType,m.Type,ct);
            int id = await Insert(c,tx,"INSERT dbo.Components(ProductId,Name,Type,Description,Status) VALUES(@Product,@Name,@Type,@Description,@Status)",ct,("@Product",m.ProductId),("@Name",m.Name.Trim()),("@Type",m.Type),("@Description",m.Description ?? ""),("@Status",m.Status));
            await Audit(c,tx,actor,"ComponentCreated","Components",id.ToString(),new { m.ProductId,m.Name,m.Type },ct);
            return id;
        },ct);
    }

    public async Task UpdateComponent(int id, ComponentSave m, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.Component(m));
        await Write(async (c,tx) =>
        {
            ComponentDto? old = await One(c,tx,ComponentSelect + " WHERE c.Id=@Id",MapComponent,ct,("@Id",id));
            if (old is null) throw DomainException.NotFound("Компонент");
            await EnsureProduct(c,tx,m.ProductId,ct);
            if (old.ProductId != m.ProductId)
            {
                object? used = await Scalar(c,tx,"SELECT (SELECT COUNT(*) FROM dbo.Initiatives WHERE ComponentId=@Id)+(SELECT COUNT(*) FROM dbo.Tasks WHERE ComponentId=@Id)+(SELECT COUNT(*) FROM dbo.KPI WHERE ComponentId=@Id)+(SELECT COUNT(*) FROM dbo.ClientProducts WHERE ComponentId=@Id)",ct,("@Id",id));
                if (used is int count && count > 0) throw DomainException.Conflict("Нельзя перенести компонент с привязанными данными в другой продукт.");
            }
            await EnsureDictionary(c,tx,DictionaryCodes.ComponentType,m.Type,ct,old.Type);
            await Execute(c,tx,"UPDATE dbo.Components SET ProductId=@Product,Name=@Name,Type=@Type,Description=@Description,Status=@Status,UpdatedAt=SYSUTCDATETIME() WHERE Id=@Id",ct,("@Id",id),("@Product",m.ProductId),("@Name",m.Name.Trim()),("@Type",m.Type),("@Description",m.Description ?? ""),("@Status",m.Status));
            await Audit(c,tx,actor,"ComponentUpdated","Components",id.ToString(),new { m.ProductId,m.Name,m.Type },ct);
            return true;
        },ct);
    }

    public async Task DeleteComponent(int id, int actor, CancellationToken ct)
    {
        await Write(async (c,tx) =>
        {
            if (await Scalar(c,tx,"SELECT Id FROM dbo.Components WITH (UPDLOCK,HOLDLOCK) WHERE Id=@Id",ct,("@Id",id)) is not int) throw DomainException.NotFound("Компонент");
            if (await Scalar(c,tx,"SELECT COUNT(*) FROM dbo.ClientProducts WHERE ComponentId=@Id",ct,("@Id",id)) is int linked && linked>0) throw DomainException.Conflict("Нельзя удалить компонент с подключёнными клиентами. Переведите его в архив, чтобы сохранить историю.");
            await Execute(c,tx,"UPDATE dbo.Initiatives SET ComponentId=NULL,UpdatedAt=SYSUTCDATETIME() WHERE ComponentId=@Id",ct,("@Id",id));
            await Execute(c,tx,"DELETE dbo.Components WHERE Id=@Id",ct,("@Id",id));
            await Audit(c,tx,actor,"ComponentDeleted","Components",id.ToString(),null,ct);
            return true;
        },ct);
    }

    public Task<IReadOnlyList<DictionaryItemDto>> Dictionaries(string? category, CancellationToken ct) => Query(DictionarySelect + " WHERE (@Category IS NULL OR Category=@Category) ORDER BY Category,SortOrder,Name",MapDictionary,ct,("@Category",category));
    public Task<DictionaryItemDto?> Dictionary(int id, CancellationToken ct) => One(DictionarySelect + " WHERE Id=@Id",MapDictionary,ct,("@Id",id));

    public async Task<int> CreateDictionary(DictionarySave m, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.Dictionary(m));
        return await Write(async (c,tx) =>
        {
            int id = await Insert(c,tx,"INSERT dbo.DictionaryItems(Category,Code,Name,SortOrder,IsActive) VALUES(@Category,@Code,@Name,@Sort,@Active)",ct,("@Category",m.Category),("@Code",m.Code.Trim()),("@Name",m.Name.Trim()),("@Sort",m.SortOrder),("@Active",m.IsActive));
            await Audit(c,tx,actor,"DictionaryCreated","DictionaryItems",id.ToString(),new { m.Category,m.Code },ct);
            return id;
        },ct);
    }

    public async Task UpdateDictionary(int id, DictionarySave m, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.Dictionary(m));
        await Write(async (c,tx) =>
        {
            DictionaryItemDto? old = await One(c,tx,DictionarySelect + " WHERE Id=@Id",MapDictionary,ct,("@Id",id));
            if (old is null) throw DomainException.NotFound("Элемент справочника");
            if ((old.Category != m.Category || !string.Equals(old.Code,m.Code,StringComparison.OrdinalIgnoreCase)) && await DictionaryInUse(c,tx,old.Category,old.Code,ct)) throw DomainException.Conflict("Нельзя изменить категорию или код используемого элемента.");
            await Execute(c,tx,"UPDATE dbo.DictionaryItems SET Category=@Category,Code=@Code,Name=@Name,SortOrder=@Sort,IsActive=@Active WHERE Id=@Id",ct,("@Id",id),("@Category",m.Category),("@Code",m.Code.Trim()),("@Name",m.Name.Trim()),("@Sort",m.SortOrder),("@Active",m.IsActive));
            await Audit(c,tx,actor,"DictionaryUpdated","DictionaryItems",id.ToString(),new { m.Category,m.Code,m.IsActive },ct);
            return true;
        },ct);
    }

    public async Task DeleteDictionary(int id, int actor, CancellationToken ct)
    {
        await Write(async (c,tx) =>
        {
            DictionaryItemDto? old = await One(c,tx,DictionarySelect + " WHERE Id=@Id",MapDictionary,ct,("@Id",id));
            if (old is null) throw DomainException.NotFound("Элемент справочника");
            if (await DictionaryInUse(c,tx,old.Category,old.Code,ct)) throw DomainException.Conflict("Элемент используется. Деактивируйте его вместо удаления.");
            await Execute(c,tx,"DELETE dbo.DictionaryItems WHERE Id=@Id",ct,("@Id",id));
            await Audit(c,tx,actor,"DictionaryDeleted","DictionaryItems",id.ToString(),new { old.Category,old.Code },ct);
            return true;
        },ct);
    }

    private static async Task<bool> DictionaryInUse(SqlConnection c, SqlTransaction tx, string category, string code, CancellationToken ct)
    {
        string sql = category switch
        {
            DictionaryCodes.ComponentType => "SELECT COUNT(*) FROM dbo.Components WHERE Type=@Code",
            DictionaryCodes.Priority => "SELECT (SELECT COUNT(*) FROM dbo.Initiatives WHERE Priority=@Code)+(SELECT COUNT(*) FROM dbo.Tasks WHERE Priority=@Code)",
            DictionaryCodes.RiskLevel => "SELECT COUNT(*) FROM dbo.Risks WHERE Level=@Code",
            DictionaryCodes.KpiUnit => "SELECT COUNT(*) FROM dbo.KPI WHERE Unit=@Code",
            _ => throw DomainException.Conflict("Недопустимая категория.")
        };
        return await Scalar(c,tx,sql,ct,("@Code",code)) is int n && n > 0;
    }
}
