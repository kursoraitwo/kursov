using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class GiftsForm : Form
{
    public GiftsForm(ApiClient api,int? clientId=null,string? clientType=null)
    {
        Text=clientId is null ? "Подарки" : "Подарки клиента"; StartPosition=FormStartPosition.CenterParent; MinimumSize=new Size(860,540); ClientSize=new Size(980,620); AutoScaleMode=AutoScaleMode.Dpi; Font=new Font("Segoe UI",10F);
        var tabs=new TabControl { Dock=DockStyle.Fill };
        var issuance=new TabPage("Назначение и выдача"); ClientUi.Embed(issuance,new GiftIssuancesForm(api,clientId,clientType)); tabs.TabPages.Add(issuance);
        var catalog=new TabPage("Каталог и настройки"); ClientUi.Embed(catalog,new GiftCatalogForm(api)); tabs.TabPages.Add(catalog); Controls.Add(tabs);
    }
}

internal sealed class GiftCatalogForm : CrudForm<GiftCatalogDto>
{
    public GiftCatalogForm(ApiClient api) : base(api,"Каталог подарков")
    {
        CanCreate=CanEdit=Ui.HasRole(api,Roles.ProductManager); ConfigureActions();
        Column("GiftId","№",45); Column("Name","Подарок",190); Column("AgeCategory","Возрастная категория",140); Column("MinAge","Мин. возраст",85); Column("MaxAge","Макс. возраст",85); Column("StatusName","Доступность",100);
        Filter("Доступность",g=>g.IsActive,g=>g.StatusName,[new Option(true,"Доступен"),new Option(false,"Недоступен")]);
    }
    protected override async Task<IReadOnlyList<GiftCatalogDto>> FetchAsync() => await Api.Get<List<GiftCatalogDto>>("api/gifts/catalog");
    protected override long Id(GiftCatalogDto item) => item.GiftId;
    protected override string SearchText(GiftCatalogDto item) => $"{item.Name} {item.AgeCategory} {item.StatusName}";
    protected override Task<IReadOnlyList<EditorField>> FieldsAsync(GiftCatalogDto? item) => Task.FromResult<IReadOnlyList<EditorField>>([EditorField.Text("name","Название",item?.Name,true,200),EditorField.Text("ageCategory","Возрастная категория",item?.AgeCategory,true,100),EditorField.Integer("minAge","Минимальный возраст",item?.MinAge ?? 0,0,120),EditorField.Integer("maxAge","Максимальный возраст",item?.MaxAge ?? 17,0,120),EditorField.Bool("isActive","Доступен",item?.IsActive ?? true)]);
    protected override async Task SaveAsync(GiftCatalogDto? item,Dictionary<string,object?> values) { if (item is null) await Api.Post<GiftCatalogDto>("api/gifts/catalog",values); else await Api.Put<GiftCatalogDto>($"api/gifts/catalog/{item.GiftId}",values); }
    protected override string EditorTitle(GiftCatalogDto? item) => item is null ? "Добавление подарка" : "Изменение подарка";
}

internal sealed class GiftIssuancesForm : CrudForm<GiftIssuanceDto>
{
    private readonly int? _clientId;
    public GiftIssuancesForm(ApiClient api,int? clientId,string? clientType) : base(api,"Назначение и выдача подарков")
    {
        _clientId=clientId;
        Column("GiftIssuanceId","№",45); Column("ClientName","Ребёнок",155); Column("GiftName","Подарок",165); Column("AgeCategory","Возрастная категория",130); Column("GiftDate","Дата выдачи",105); Column("IssuedByName","Сотрудник",130); Column("StatusName","Статус",100);
        Filter("Статус",g=>g.Status,g=>g.StatusName,ClientCodes.GiftStatuses.Select(x=>new Option(x,ClientCodes.StatusLabel(x,ClientCodes.Gift))));
        Action("История",async item=>{ var data=await Api.Get<List<ClientProductHistoryDto>>($"api/clientproducts/{item.ClientProductId}/history"); using var form=new ClientHistoryForm(item.GiftName,data); form.ShowDialog(this); });
        Action("Изменить статус",async item=>{ using var dialog=new EditorDialog("Статус подарка",[EditorField.Combo("status","Статус",ClientCodes.GiftStatuses.Select(x=>new Option(x,ClientCodes.StatusLabel(x,ClientCodes.Gift))),item.Status,true),EditorField.Date("giftDate","Дата выдачи",item.GiftDate)]); if (dialog.ShowDialog(this)!=DialogResult.OK) return; await Api.Patch<GiftIssuanceDto>($"api/gifts/issuances/{item.GiftIssuanceId}/status",dialog.Values); await RefreshData(); },item=>item?.Status!=ClientCodes.Issued,Ui.HasRole(api,Roles.ProductManager));
        var assign=ClientUi.Button("Назначить / выдать",Assign); assign.Enabled=Ui.HasRole(api,Roles.ProductManager) && (clientType is null || clientType==ClientCodes.Child); Toolbar.Controls.Add(assign);
    }
    protected override async Task<IReadOnlyList<GiftIssuanceDto>> FetchAsync() => await Api.Get<List<GiftIssuanceDto>>(Ui.Query("api/gifts/issuances",("clientId",_clientId)));
    protected override long Id(GiftIssuanceDto item) => item.GiftIssuanceId;
    protected override string SearchText(GiftIssuanceDto item) => $"{item.ClientName} {item.GiftName} {item.AgeCategory} {item.IssuedByName} {item.StatusName}";
    private async Task Assign()
    {
        var gifts=await Api.Get<List<GiftCatalogDto>>("api/gifts/catalog?active=true");
        var fields=new List<EditorField>();
        if (_clientId is null) fields.Add(EditorField.Combo("clientId","Ребёнок",await ClientUi.Clients(Api,ClientCodes.Child,true),null,true));
        fields.AddRange([EditorField.Combo("giftId","Подарок",gifts.Select(g=>new Option(g.GiftId,$"{g.Name} · {g.AgeCategory}")),null,true),EditorField.Combo("status","Статус",ClientCodes.GiftStatuses.Select(x=>new Option(x,ClientCodes.StatusLabel(x,ClientCodes.Gift))),ClientCodes.Assigned,true),EditorField.Date("giftDate","Дата выдачи (для «Выдан»)")]);
        using var dialog=new EditorDialog("Назначение / выдача подарка",fields); if (dialog.ShowDialog(this)!=DialogResult.OK) return;
        var model=new GiftIssuanceSave { ClientId=_clientId ?? ClientUi.Int(dialog.Values,"clientId"),GiftId=ClientUi.Int(dialog.Values,"giftId"),Status=ClientUi.Str(dialog.Values,"status"),GiftDate=ClientUi.OptionalDate(dialog.Values,"giftDate") };
        await Api.Post<GiftIssuanceDto>("api/gifts/issuances",model); await RefreshData();
    }
}
