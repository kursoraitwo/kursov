using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.Data.SqlClient;

namespace ChildProduct.Server.Data;

public sealed partial class SqlRepository
{
    private const string KpiSelect = "SELECT k.Id,k.ProductId,p.Name AS ProductName,k.ComponentId,c.Name AS ComponentName,k.Name,k.Description,k.Unit,COALESCE(d.Name,k.Unit) AS UnitName,k.Direction,k.CreatedAt,k.UpdatedAt FROM dbo.KPI k JOIN dbo.Products p ON p.Id=k.ProductId LEFT JOIN dbo.Components c ON c.Id=k.ComponentId LEFT JOIN dbo.DictionaryItems d ON d.Category=N'KpiUnit' AND d.Code COLLATE DATABASE_DEFAULT=k.Unit";
    private const string ValueSelect = "SELECT v.Id,v.KpiId,v.PeriodStart,v.PlanValue,v.ActualValue,v.Comment,v.UpdatedBy,u.FullName AS UpdatedByName,v.CreatedAt,v.UpdatedAt FROM dbo.KPIValues v JOIN dbo.Users u ON u.Id=v.UpdatedBy";

    private static KpiDto MapKpi(SqlDataReader r) => new() { Id=I(r,"Id"),ProductId=I(r,"ProductId"),ProductName=S(r,"ProductName"),ComponentId=NI(r,"ComponentId"),ComponentName=NS(r,"ComponentName"),Name=S(r,"Name"),Description=S(r,"Description"),Unit=S(r,"Unit"),UnitName=S(r,"UnitName"),Direction=S(r,"Direction"),CreatedAt=DT(r,"CreatedAt"),UpdatedAt=DT(r,"UpdatedAt") };
    private static KpiValueDto MapValue(SqlDataReader r) => new() { Id=I(r,"Id"),KpiId=I(r,"KpiId"),PeriodStart=D(r,"PeriodStart"),PlanValue=ND(r,"PlanValue"),ActualValue=ND(r,"ActualValue"),Comment=S(r,"Comment"),UpdatedBy=I(r,"UpdatedBy"),UpdatedByName=S(r,"UpdatedByName"),CreatedAt=DT(r,"CreatedAt"),UpdatedAt=DT(r,"UpdatedAt") };

    public Task<IReadOnlyList<KpiDto>> Kpis(int? productId, string? search, CancellationToken ct) => Query(KpiSelect + " WHERE (@Product IS NULL OR k.ProductId=@Product) AND (@Search IS NULL OR CHARINDEX(@Search,k.Name)>0 OR CHARINDEX(@Search,k.Description)>0) ORDER BY p.Name,k.Name",MapKpi,ct,("@Product",productId),("@Search",search));
    public Task<KpiDto?> Kpi(int id, CancellationToken ct) => One(KpiSelect + " WHERE k.Id=@Id",MapKpi,ct,("@Id",id));

    public async Task<int> CreateKpi(KpiSave m, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.Kpi(m));
        return await Write(async (c,tx) =>
        {
            await EnsureProduct(c,tx,m.ProductId,ct); await EnsureComponent(c,tx,m.ComponentId,m.ProductId,ct); await EnsureDictionary(c,tx,DictionaryCodes.KpiUnit,m.Unit,ct);
            int id = await Insert(c,tx,"INSERT dbo.KPI(ProductId,ComponentId,Name,Description,Unit,Direction) VALUES(@Product,@Component,@Name,@Description,@Unit,@Direction)",ct,("@Product",m.ProductId),("@Component",m.ComponentId),("@Name",m.Name.Trim()),("@Description",m.Description ?? ""),("@Unit",m.Unit),("@Direction",m.Direction));
            await Audit(c,tx,actor,"KpiCreated","KPI",id.ToString(),new { m.Name,m.ProductId },ct);
            return id;
        },ct);
    }

    public async Task UpdateKpi(int id, KpiSave m, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.Kpi(m));
        await Write(async (c,tx) =>
        {
            KpiDto? old = await One(c,tx,KpiSelect + " WHERE k.Id=@Id",MapKpi,ct,("@Id",id));
            if (old is null) throw DomainException.NotFound("Показатель KPI");
            await EnsureProduct(c,tx,m.ProductId,ct); await EnsureComponent(c,tx,m.ComponentId,m.ProductId,ct); await EnsureDictionary(c,tx,DictionaryCodes.KpiUnit,m.Unit,ct,old.Unit);
            if (old.ProductId != m.ProductId && await Scalar(c,tx,"SELECT COUNT(*) FROM dbo.KPIValues WHERE KpiId=@Id",ct,("@Id",id)) is int n && n>0) throw DomainException.Conflict("Нельзя перенести KPI с историей в другой продукт.");
            await Execute(c,tx,"UPDATE dbo.KPI SET ProductId=@Product,ComponentId=@Component,Name=@Name,Description=@Description,Unit=@Unit,Direction=@Direction,UpdatedAt=SYSUTCDATETIME() WHERE Id=@Id",ct,("@Id",id),("@Product",m.ProductId),("@Component",m.ComponentId),("@Name",m.Name.Trim()),("@Description",m.Description ?? ""),("@Unit",m.Unit),("@Direction",m.Direction));
            await Audit(c,tx,actor,"KpiUpdated","KPI",id.ToString(),new { m.Name,m.Direction },ct);
            return true;
        },ct);
    }

    public async Task DeleteKpi(int id, int actor, CancellationToken ct)
    {
        await Write(async (c,tx) =>
        {
            if (await Execute(c,tx,"DELETE dbo.KPI WHERE Id=@Id",ct,("@Id",id)) == 0) throw DomainException.NotFound("Показатель KPI");
            await Audit(c,tx,actor,"KpiDeleted","KPI",id.ToString(),new { CascadeValues=true },ct);
            return true;
        },ct);
    }

    public async Task<IReadOnlyList<KpiValueDto>> KpiValues(int kpiId, CancellationToken ct)
    {
        if (await Kpi(kpiId,ct) is null) throw DomainException.NotFound("Показатель KPI");
        return await Query(ValueSelect + " WHERE v.KpiId=@Id ORDER BY v.PeriodStart DESC",MapValue,ct,("@Id",kpiId));
    }

    public Task<KpiValueDto?> KpiValue(int kpiId, int id, CancellationToken ct) => One(ValueSelect + " WHERE v.Id=@Id AND v.KpiId=@Kpi",MapValue,ct,("@Id",id),("@Kpi",kpiId));

    private static async Task EnsureKpi(SqlConnection c, SqlTransaction tx, int id, CancellationToken ct)
    {
        if (await Scalar(c,tx,"SELECT COUNT(*) FROM dbo.KPI WHERE Id=@Id",ct,("@Id",id)) is not int n || n==0) throw DomainException.NotFound("Показатель KPI");
    }

    public async Task<int> CreateKpiValue(int kpiId, KpiValueSave m, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.KpiValue(m));
        DateOnly period = KpiCalculations.Month(m.PeriodStart);
        return await Write(async (c,tx) =>
        {
            await EnsureKpi(c,tx,kpiId,ct);
            int id = await Insert(c,tx,"INSERT dbo.KPIValues(KpiId,PeriodStart,PlanValue,ActualValue,Comment,UpdatedBy) VALUES(@Kpi,@Period,@Plan,@Actual,@Comment,@Actor)",ct,("@Kpi",kpiId),("@Period",period),("@Plan",m.PlanValue),("@Actual",m.ActualValue),("@Comment",m.Comment ?? ""),("@Actor",actor));
            await Audit(c,tx,actor,"KpiValueCreated","KPIValues",id.ToString(),new { KpiId=kpiId,Period=period,m.PlanValue,m.ActualValue },ct);
            return id;
        },ct);
    }

    public async Task UpdateKpiValue(int kpiId, int id, KpiValueSave m, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.KpiValue(m));
        DateOnly period = KpiCalculations.Month(m.PeriodStart);
        await Write(async (c,tx) =>
        {
            if (await One(c,tx,"SELECT Id FROM dbo.KPIValues WHERE Id=@Id AND KpiId=@Kpi",r => r.GetInt32(0).ToString(),ct,("@Id",id),("@Kpi",kpiId)) is null) throw DomainException.NotFound("Значение KPI");
            await Execute(c,tx,"UPDATE dbo.KPIValues SET PeriodStart=@Period,PlanValue=@Plan,ActualValue=@Actual,Comment=@Comment,UpdatedBy=@Actor,UpdatedAt=SYSUTCDATETIME() WHERE Id=@Id AND KpiId=@Kpi",ct,("@Id",id),("@Kpi",kpiId),("@Period",period),("@Plan",m.PlanValue),("@Actual",m.ActualValue),("@Comment",m.Comment ?? ""),("@Actor",actor));
            await Audit(c,tx,actor,"KpiValueUpdated","KPIValues",id.ToString(),new { KpiId=kpiId,Period=period,m.PlanValue,m.ActualValue },ct);
            return true;
        },ct);
    }

    public async Task DeleteKpiValue(int kpiId, int id, int actor, CancellationToken ct)
    {
        await Write(async (c,tx) =>
        {
            if (await Execute(c,tx,"DELETE dbo.KPIValues WHERE Id=@Id AND KpiId=@Kpi",ct,("@Id",id),("@Kpi",kpiId)) == 0) throw DomainException.NotFound("Значение KPI");
            await Audit(c,tx,actor,"KpiValueDeleted","KPIValues",id.ToString(),new { KpiId=kpiId },ct);
            return true;
        },ct);
    }
}
