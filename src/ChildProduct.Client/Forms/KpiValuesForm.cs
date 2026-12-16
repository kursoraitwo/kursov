using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class KpiValuesForm : CrudForm<KpiValueDto>
{
    private readonly KpiDto _kpi;
    public KpiValuesForm(ApiClient api,KpiDto kpi) : base(api,$"Значения KPI — {kpi.Name}")
    {
        _kpi=kpi; CanCreate=CanEdit=CanDelete=Ui.HasRole(api,Roles.Analyst); ConfigureActions();
        Column("Id","ID",45); Column("PeriodStart","Период",100); Column("PlanValue","План",100); Column("ActualValue","Факт",100); Column("Comment","Комментарий",220); Column("UpdatedByName","Автор изменения",150); Column("UpdatedAt","Изменено",125);
    }
    protected override async Task<IReadOnlyList<KpiValueDto>> FetchAsync() => await Api.Get<List<KpiValueDto>>($"api/kpi/{_kpi.Id}/values");
    protected override long Id(KpiValueDto item) => item.Id;
    protected override string SearchText(KpiValueDto item) => $"{item.PeriodStart:yyyy-MM} {item.Comment} {item.UpdatedByName}";
    protected override Task<IReadOnlyList<EditorField>> FieldsAsync(KpiValueDto? item) => Task.FromResult<IReadOnlyList<EditorField>>([EditorField.Date("periodStart","Период (первый день месяца)",item?.PeriodStart ?? KpiCalculations.Month(DateOnly.FromDateTime(DateTime.Today)),true),EditorField.Number("planValue","План",item?.PlanValue),EditorField.Number("actualValue","Факт",item?.ActualValue),EditorField.Multi("comment","Комментарий",item?.Comment,2000)]);
    protected override async Task SaveAsync(KpiValueDto? item,Dictionary<string,object?> values) { if (item is null) await Api.Post<KpiValueDto>($"api/kpi/{_kpi.Id}/values",values); else await Api.Put<KpiValueDto>($"api/kpi/{_kpi.Id}/values/{item.Id}",values); }
    protected override Task DeleteAsync(KpiValueDto item) => Api.Delete($"api/kpi/{_kpi.Id}/values/{item.Id}");
    protected override string DeleteMessage(KpiValueDto item) => $"Удалить значения за {item.PeriodStart:yyyy-MM}?";
}
