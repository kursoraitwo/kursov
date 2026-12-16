using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class InitiativesForm : CrudForm<InitiativeDto>
{
    public InitiativesForm(ApiClient api) : base(api,"Инициативы")
    {
        CanCreate=CanEdit=Ui.HasRole(api,Roles.ProductManager); CanDelete=Ui.HasRole(api,Roles.ProductManager,Roles.Admin); ConfigureActions();
        Column("Id","№",45); Column("Title","Инициатива",180); Column("ProductName","Продукт",115); Column("ComponentName","Компонент",120); Column("PriorityName","Приоритет",90); Column("Status","Статус",115); Column("ProposedByName","Автор",110); Column("ApprovedByName","Решение",110);
        Filter("Продукт",i=>i.ProductId,i=>i.ProductName); Filter("Статус",i=>i.Status,i=>Statuses.Label(i.Status),Lookups.Statuses(Statuses.Initiative));
        Action("На согласование",async item=>{ await Api.NoContent(HttpMethod.Post,$"api/initiatives/{item.Id}/submit"); await RefreshData(); },item=>item?.Status is "Draft" or "Rejected",Ui.HasRole(api,Roles.ProductManager));
        Action("Отозвать",async item=>{ await Api.NoContent(HttpMethod.Post,$"api/initiatives/{item.Id}/withdraw"); await RefreshData(); },item=>item?.Status=="Pending",Ui.HasRole(api,Roles.ProductManager));
        Action("Решение",async item=>await Decide(item),item=>item?.Status=="Pending",Ui.HasRole(api,Roles.Head));
    }
    protected override async Task<IReadOnlyList<InitiativeDto>> FetchAsync() => await Api.Get<List<InitiativeDto>>("api/initiatives");
    protected override long Id(InitiativeDto item) => item.Id;
    protected override string SearchText(InitiativeDto item) => $"{item.Title} {item.Description} {item.ProductName} {item.ComponentName} {item.ProposedByName} {item.PriorityName} {item.Priority} {item.Status} {Statuses.Label(item.Status)}";
    protected override bool CanEditItem(InitiativeDto item) => item.Status is "Draft" or "Rejected";
    protected override bool CanDeleteItem(InitiativeDto item) => Ui.HasRole(Api,Roles.Admin) || item.Status!="Approved";
    protected override async Task<IReadOnlyList<EditorField>> FieldsAsync(InitiativeDto? item)
    {
        Option[] components=Lookups.WithCurrent(await Lookups.Components(Api),item?.ComponentId,item?.ComponentName);
        return [EditorField.Combo("productId","Продукт",await Lookups.Products(Api),item?.ProductId,true),EditorField.Combo("componentId","Компонент",Lookups.Optional(components),item?.ComponentId),EditorField.Text("title","Название",item?.Title,true,250),EditorField.Multi("description","Описание",item?.Description,4000),EditorField.Combo("priority","Приоритет",await Lookups.Dictionary(Api,DictionaryCodes.Priority,item?.Priority),item?.Priority,true)];
    }
    protected override async Task SaveAsync(InitiativeDto? item,Dictionary<string,object?> values) { if (item is null) await Api.Post<InitiativeDto>("api/initiatives",values); else await Api.Put<InitiativeDto>($"api/initiatives/{item.Id}",values); }
    protected override Task DeleteAsync(InitiativeDto item) => Api.Delete($"api/initiatives/{item.Id}");
    protected override string DeleteMessage(InitiativeDto item) => $"Удалить инициативу «{item.Title}»?";

    private async Task Decide(InitiativeDto item)
    {
        using var dialog=new EditorDialog("Решение по инициативе",[EditorField.Combo("decision","Решение",Lookups.Statuses(Statuses.Decisions),"Approved",true),EditorField.Multi("comment","Комментарий (обязателен при отклонении)",maxLength:2000)]);
        if (dialog.ShowDialog(this)!=DialogResult.OK) return;
        await Api.NoContent(HttpMethod.Post,$"api/initiatives/{item.Id}/decision",dialog.Values); await RefreshData();
    }
}
