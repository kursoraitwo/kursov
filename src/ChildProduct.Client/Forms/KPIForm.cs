using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class KPIForm : CrudForm<KpiDto>
{
    public KPIForm(ApiClient api) : base(api,"Показатели KPI")
    {
        CanCreate=CanEdit=CanDelete=Ui.HasRole(api,Roles.Analyst); ConfigureActions();
        Column("Id","№",45); Column("Name","Показатель",170); Column("ProductName","Продукт",115); Column("ComponentName","Компонент",120); Column("UnitName","Единица",95); Column("Direction","Направление",125); Column("Description","Описание",180);
        Filter("Продукт",k=>k.ProductId,k=>k.ProductName);
        Action("Значения",item=>{ using var form=new KpiValuesForm(Api,item); form.ShowDialog(this); return Task.CompletedTask; });
    }
    protected override async Task<IReadOnlyList<KpiDto>> FetchAsync() => await Api.Get<List<KpiDto>>("api/kpi");
    protected override long Id(KpiDto item) => item.Id;
    protected override string SearchText(KpiDto item) => $"{item.Name} {item.Description} {item.ProductName} {item.ComponentName} {item.UnitName} {item.Unit} {item.Direction} {Statuses.Label(item.Direction)}";
    protected override async Task<IReadOnlyList<EditorField>> FieldsAsync(KpiDto? item)
    {
        Option[] components=Lookups.WithCurrent(await Lookups.Components(Api),item?.ComponentId,item?.ComponentName);
        return [EditorField.Combo("productId","Продукт",await Lookups.Products(Api),item?.ProductId,true),EditorField.Combo("componentId","Компонент",Lookups.Optional(components),item?.ComponentId),EditorField.Text("name","Название",item?.Name,true,200),EditorField.Multi("description","Описание",item?.Description,2000),EditorField.Combo("unit","Единица",await Lookups.Dictionary(Api,DictionaryCodes.KpiUnit,item?.Unit),item?.Unit,true),EditorField.Combo("direction","Направление",Lookups.Statuses(Statuses.Direction),item?.Direction ?? "HigherIsBetter",true)];
    }
    protected override async Task SaveAsync(KpiDto? item,Dictionary<string,object?> values) { if (item is null) await Api.Post<KpiDto>("api/kpi",values); else await Api.Put<KpiDto>($"api/kpi/{item.Id}",values); }
    protected override Task DeleteAsync(KpiDto item) => Api.Delete($"api/kpi/{item.Id}");
    protected override string DeleteMessage(KpiDto item) => $"Удалить KPI «{item.Name}» и все его значения?";
}
