using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class RisksForm : CrudForm<RiskDto>
{
    public RisksForm(ApiClient api) : base(api,"Риски")
    {
        CanCreate=CanEdit=CanDelete=Ui.HasRole(api,Roles.ProductManager); ConfigureActions();
        Column("Id","№",45); Column("Title","Риск",170); Column("ProductName","Продукт",110); Column("InitiativeTitle","Инициатива",130); Column("LevelName","Уровень",85); Column("Probability","Вероятность",90); Column("Impact","Влияние",75); Column("OwnerName","Владелец",110); Column("Status","Статус",95);
        Filter("Продукт",r=>r.ProductId,r=>r.ProductName); Filter("Статус",r=>r.Status,r=>Statuses.Label(r.Status),Lookups.Statuses(Statuses.Risk));
    }
    protected override async Task<IReadOnlyList<RiskDto>> FetchAsync() => await Api.Get<List<RiskDto>>("api/risks");
    protected override long Id(RiskDto item) => item.Id;
    protected override string SearchText(RiskDto item) => $"{item.Title} {item.Description} {item.ProductName} {item.OwnerName} {item.Mitigation} {item.LevelName} {item.Level} {item.Status} {Statuses.Label(item.Status)}";
    protected override async Task<IReadOnlyList<EditorField>> FieldsAsync(RiskDto? item)
    {
        Option[] users=Lookups.WithCurrent(await Lookups.Assignees(Api),item?.OwnerId,item?.OwnerName);
        Option[] initiatives=Lookups.WithCurrent(await Lookups.Initiatives(Api),item?.InitiativeId,item?.InitiativeTitle);
        return [EditorField.Combo("productId","Продукт",await Lookups.Products(Api),item?.ProductId,true),EditorField.Combo("initiativeId","Инициатива",Lookups.Optional(initiatives),item?.InitiativeId),EditorField.Text("title","Название",item?.Title,true,250),EditorField.Multi("description","Описание",item?.Description,4000),EditorField.Combo("level","Уровень",await Lookups.Dictionary(Api,DictionaryCodes.RiskLevel,item?.Level),item?.Level,true),EditorField.Integer("probability","Вероятность (1–5)",item?.Probability ?? 1,1,5),EditorField.Integer("impact","Влияние (1–5)",item?.Impact ?? 1,1,5),EditorField.Multi("mitigation","Меры",item?.Mitigation,4000),EditorField.Combo("ownerId","Владелец",Lookups.Optional(users),item?.OwnerId),EditorField.Combo("status","Статус",Lookups.Statuses(Statuses.Risk),item?.Status ?? "Open",true)];
    }
    protected override async Task SaveAsync(RiskDto? item,Dictionary<string,object?> values) { if (item is null) await Api.Post<RiskDto>("api/risks",values); else await Api.Put<RiskDto>($"api/risks/{item.Id}",values); }
    protected override Task DeleteAsync(RiskDto item) => Api.Delete($"api/risks/{item.Id}");
    protected override string DeleteMessage(RiskDto item) => $"Удалить риск «{item.Title}»?";
}
