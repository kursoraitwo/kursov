using System.Text.Json;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.Data.SqlClient;

namespace ChildProduct.Server.Data;

public sealed partial class SqlRepository
{
    private static readonly JsonSerializerOptions ClientJson=new(JsonSerializerDefaults.Web);
    private const string ComponentServiceSelect="SELECT c.Id AS ComponentId,c.Name AS ComponentName,s.ServiceCategory,s.ServiceCode,s.Conditions,s.SettingsJson FROM dbo.Components c LEFT JOIN dbo.ComponentServiceSettings s ON s.ComponentId=c.Id";

    private static ComponentServiceSettingsDto MapComponentService(SqlDataReader r)
    {
        string? json=NS(r,"SettingsJson"); ComponentServiceOptions? options=null;
        if (!string.IsNullOrWhiteSpace(json)) try { options=JsonSerializer.Deserialize<ComponentServiceOptions>(json,ClientJson); } catch (JsonException) { }
        options ??= new(); options.InsuranceOptions ??= [];
        return new() { ComponentId=I(r,"ComponentId"),ComponentName=S(r,"ComponentName"),ServiceCategory=ClientCodes.Category(NS(r,"ServiceCategory") ?? ClientCodes.Other),ServiceCode=NS(r,"ServiceCode"),Conditions=NS(r,"Conditions") ?? "",Options=options };
    }

    public Task<ComponentServiceSettingsDto?> ComponentService(int componentId,CancellationToken ct) => One(ComponentServiceSelect+" WHERE c.Id=@Id",MapComponentService,ct,("@Id",componentId));
    public Task<IReadOnlyList<ComponentServiceSettingsDto>> ComponentServices(int? productId,CancellationToken ct) => Query(ComponentServiceSelect+" WHERE (@Product IS NULL OR c.ProductId=@Product) AND s.ComponentId IS NOT NULL ORDER BY c.Name",MapComponentService,ct,("@Product",productId));

    public async Task SaveComponentService(int componentId,ComponentServiceSettingsSave m,int actor,CancellationToken ct)
    {
        NormalizeServiceSettings(m); DomainException.Validate(ClientValidation.Settings(m));
        await Write(async (c,tx) =>
        {
            var old=await One(c,tx,ComponentServiceSelect+" WHERE c.Id=@Id",MapComponentService,ct,("@Id",componentId));
            if (old is null) throw DomainException.NotFound("Компонент");
            if (old.ServiceCategory!=m.ServiceCategory && await Scalar(c,tx,"SELECT COUNT(*) FROM dbo.ClientProducts WHERE ComponentId=@Id",ct,("@Id",componentId)) is int n && n>0) throw DomainException.Conflict("Нельзя изменить категорию компонента, к которому уже есть подключения.");
            if (!string.IsNullOrWhiteSpace(m.ServiceCode) && await Scalar(c,tx,"SELECT COUNT(*) FROM dbo.ComponentServiceSettings WHERE ServiceCode=@Code AND ComponentId<>@Id",ct,("@Code",m.ServiceCode),("@Id",componentId)) is int duplicates && duplicates>0) throw DomainException.Conflict("Код услуги уже используется другим компонентом.");
            string json=JsonSerializer.Serialize(m.Options,ClientJson);
            await Execute(c,tx,"IF EXISTS (SELECT 1 FROM dbo.ComponentServiceSettings WHERE ComponentId=@Id) UPDATE dbo.ComponentServiceSettings SET ServiceCategory=@Category,ServiceCode=@Code,Conditions=@Conditions,SettingsJson=@Settings,UpdatedAt=SYSUTCDATETIME() WHERE ComponentId=@Id ELSE INSERT dbo.ComponentServiceSettings(ComponentId,ServiceCategory,ServiceCode,Conditions,SettingsJson) VALUES(@Id,@Category,@Code,@Conditions,@Settings)",ct,("@Id",componentId),("@Category",m.ServiceCategory),("@Code",m.ServiceCode),("@Conditions",m.Conditions),("@Settings",json));
            await Audit(c,tx,actor,"ComponentServiceSettingsUpdated","Components",componentId.ToString(),new { ServiceCategory=m.ServiceCategory,ServiceCode=m.ServiceCode },ct); return true;
        },ct);
    }

    private static ComponentServiceSettingsDto DefaultService(ComponentDto component) => new() { ComponentId=component.Id,ComponentName=component.Name,ServiceCategory=ClientCodes.Other };

    private static async Task<ComponentServiceSettingsDto> RequireComponentService(SqlConnection c,SqlTransaction tx,int id,CancellationToken ct)
    {
        return await One(c,tx,ComponentServiceSelect+" WHERE c.Id=@Id",MapComponentService,ct,("@Id",id)) ?? throw DomainException.NotFound("Компонент");
    }

    private static void NormalizeServiceSettings(ComponentServiceSettingsSave m)
    {
        m.ServiceCategory=ClientCodes.Category(m.ServiceCategory); m.ServiceCode=string.IsNullOrWhiteSpace(m.ServiceCode) ? null : m.ServiceCode.Trim(); m.Conditions=m.Conditions?.Trim() ?? ""; m.Options ??= new(); m.Options.InsuranceOptions ??= [];
        if (m.Options.Currency is not null) m.Options.Currency=m.Options.Currency.Trim().ToUpperInvariant();
        if (m.Options.CardType is not null) m.Options.CardType=ClientCodes.CardType(m.Options.CardType);
        if (m.Options.CapitalizationPeriod is not null) m.Options.CapitalizationPeriod=ClientCodes.CapitalizationCode(m.Options.CapitalizationPeriod);
    }
}
