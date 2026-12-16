using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class ComponentsForm : CrudForm<ComponentDto>
{
    public ComponentsForm(ApiClient api) : base(api,"Компоненты продукта")
    {
        CanCreate=CanEdit=CanDelete=Ui.HasRole(api,Roles.ProductManager); ConfigureActions();
        Column("Id","№",45); Column("Name","Компонент",170); Column("ProductName","Продукт",120); Column("TypeName","Тип",105); Column("Status","Статус",95); Column("Description","Описание",190);
        Filter("Продукт",c=>c.ProductId,c=>c.ProductName); Filter("Статус",c=>c.Status,c=>Statuses.Label(c.Status),Lookups.Statuses(Statuses.Component));
        Action("Подключённые клиенты",item=>{ using var form=new ComponentClientsForm(Api,item); form.ShowDialog(this); return Task.CompletedTask; },visible:Ui.HasRole(api,Roles.ProductManager,Roles.Head,Roles.Analyst));
        Action(Ui.HasRole(api,Roles.ProductManager) ? "Настройки услуги" : "Условия услуги",item=>ComponentServiceForm.Show(this,Api,item),visible:Ui.HasRole(api,Roles.ProductManager,Roles.Head,Roles.Analyst));
        Action("Отключить",async item=>{ if (!Ui.Confirm($"Отключить компонент «{item.Name}»? История подключений сохранится.")) return; await Api.Put<ComponentDto>($"api/components/{item.Id}",new ComponentSave { ProductId=item.ProductId,Name=item.Name,Type=item.Type,Description=item.Description,Status="Archived" }); await RefreshData(); },item=>item?.Status!="Archived",Ui.HasRole(api,Roles.ProductManager));
    }
    protected override async Task<IReadOnlyList<ComponentDto>> FetchAsync() => await Api.Get<List<ComponentDto>>("api/components");
    protected override long Id(ComponentDto item) => item.Id;
    protected override string SearchText(ComponentDto item) => $"{item.Name} {item.ProductName} {item.TypeName} {item.Type} {item.Description} {item.Status} {Statuses.Label(item.Status)}";
    protected override async Task<IReadOnlyList<EditorField>> FieldsAsync(ComponentDto? item)
    {
        return [EditorField.Combo("productId","Продукт",await Lookups.Products(Api),item?.ProductId,true),EditorField.Text("name","Название",item?.Name,true,200),EditorField.Combo("type","Тип",await Lookups.Dictionary(Api,DictionaryCodes.ComponentType,item?.Type),item?.Type,true),EditorField.Multi("description","Описание",item?.Description,2000),EditorField.Combo("status","Статус",Lookups.Statuses(Statuses.Component),item?.Status ?? "Active",true)];
    }
    protected override async Task SaveAsync(ComponentDto? item,Dictionary<string,object?> values) { if (item is null) await Api.Post<ComponentDto>("api/components",values); else await Api.Put<ComponentDto>($"api/components/{item.Id}",values); }
    protected override Task DeleteAsync(ComponentDto item) => Api.Delete($"api/components/{item.Id}");
    protected override string DeleteMessage(ComponentDto item) => $"Удалить компонент «{item.Name}»? Связи в инициативах, задачах и KPI будут очищены. Если есть подключённые клиенты, используйте «Отключить» — история сохранится.";
}
