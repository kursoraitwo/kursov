using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class ClientProductsForm : CrudForm<ClientProductDto>
{
    private readonly int? _clientId;
    private readonly string? _category;
    public ClientProductsForm(ApiClient api,int? clientId=null,string? clientType=null,string? category=null) : base(api,category is null ? (clientId is null ? "Подключённые услуги" : "Комплексный продукт «Детский»") : ClientCodes.CategoryLabel(category))
    {
        _clientId=clientId; _category=category;
        Column("ClientProductId","№",45); Column("ClientName","Клиент",135); Column("ComponentName","Компонент / услуга",185); Column("ServiceCategoryName","Категория",110); Column("StartDate","Начало",90); Column("EndDate","Окончание",90); Column("ServiceStatusName","Статус услуги",120); Column("StatusName","Общий статус",105);
        if (category is null) Filter("Категория",p=>p.ServiceCategory,p=>p.ServiceCategoryName,ClientUi.Categories()); Filter("Статус",p=>p.Status,p=>p.StatusName,ClientUi.ConnectionStatuses());
        Action("Подробности",async item=>{ var detail=await Api.Get<ClientProductDto>($"api/clientproducts/{item.ClientProductId}"); using var form=new ClientProductDetailForm(Api,detail); form.ShowDialog(this); });
        Grid.CellDoubleClick+=async (_,e)=>{ if (e.RowIndex>=0 && Selected is { } item) await Ui.Run(async ()=>{ var detail=await Api.Get<ClientProductDto>($"api/clientproducts/{item.ClientProductId}"); using var form=new ClientProductDetailForm(Api,detail); form.ShowDialog(this); }); };
        Action("История",async item=>{ await ShowHistory(item); });
        Action("Изменить",async item=>{ if (item.ServiceCategory==ClientCodes.Gift) { Ui.Info("Подарки изменяются в разделе «Подарки»."); return; } var detail=await Api.Get<ClientProductDto>($"api/clientproducts/{item.ClientProductId}"); var model=await ClientProductEditor.Open(this,Api,_clientId,detail); if (model is null) return; var saved=await Api.Put<ClientProductDto>($"api/clientproducts/{item.ClientProductId}",model); if (saved.Warnings.Count>0) Ui.Info(string.Join("\n",saved.Warnings)); await RefreshData(); },item=>item?.ServiceCategory!=ClientCodes.Gift,Ui.HasRole(api,Roles.ProductManager));
        Action("Изменить статус",async item=>{ if (item.ServiceCategory==ClientCodes.Gift) { Ui.Info("Статус подарка изменяется в разделе «Подарки»."); return; } var fields=new List<EditorField>(); if (item.ServiceCategory==ClientCodes.Other) fields.Add(EditorField.Combo("status","Общий статус",ClientUi.ConnectionStatuses(),item.Status,true)); else { fields.Add(EditorField.Combo("serviceStatus","Статус услуги",Lookups.Optional(ClientUi.ServiceStatuses(item.ServiceCategory)),null)); fields.Add(EditorField.Combo("status","Общий статус (если статус услуги не выбран)",Lookups.Optional(ClientUi.ConnectionStatuses()),item.Status)); } fields.Add(EditorField.Date("endDate","Дата окончания",item.EndDate)); using var dialog=new EditorDialog("Статус подключения",fields); if (dialog.ShowDialog(this)!=DialogResult.OK) return; await Api.Patch<ClientProductDto>($"api/clientproducts/{item.ClientProductId}/status",dialog.Values); await RefreshData(); },item=>item?.ServiceCategory!=ClientCodes.Gift,Ui.HasRole(api,Roles.ProductManager));
        var add=ClientUi.Button("Подключить услугу",Add); add.Enabled=Ui.HasRole(api,Roles.ProductManager); Toolbar.Controls.Add(add);
    }
    protected override async Task<IReadOnlyList<ClientProductDto>> FetchAsync() => await Api.Get<List<ClientProductDto>>(Ui.Query("api/clientproducts",("clientId",_clientId),("category",_category)));
    protected override long Id(ClientProductDto item) => item.ClientProductId;
    protected override string SearchText(ClientProductDto item) => $"{item.ClientName} {item.ComponentName} {item.ServiceCategoryName} {item.ServiceStatusName} {item.StatusName} {item.ServiceCode}";

    private async Task Add()
    {
        var model=await ClientProductEditor.Open(this,Api,_clientId,null,_category); if (model is null) return;
        var saved=await Api.Post<ClientProductDto>("api/clientproducts",model); if (saved.Warnings.Count>0) Ui.Info(string.Join("\n",saved.Warnings)); await RefreshData();
    }

    private async Task ShowHistory(ClientProductDto item)
    {
        var data=await Api.Get<List<ClientProductHistoryDto>>($"api/clientproducts/{item.ClientProductId}/history");
        using var form=new ClientHistoryForm(item.ComponentName,data); form.ShowDialog(this);
    }
}

internal sealed class ClientProductDetailForm : Form
{
    public ClientProductDetailForm(ApiClient api,ClientProductDto p)
    {
        Text="Услуга — "+p.ComponentName; StartPosition=FormStartPosition.CenterParent; MinimumSize=new Size(700,520); ClientSize=new Size(760,610); AutoScaleMode=AutoScaleMode.Dpi; Font=new Font("Segoe UI",10F);
        var text=new TextBox { Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Font=new Font("Segoe UI",10F),Margin=new Padding(10) };
        var lines=new List<string> { p.ComponentName,"",$"Клиент: {p.ClientName}",$"Категория: {p.ServiceCategoryName}",$"Начало: {Ui.Date(p.StartDate)}",$"Окончание: {Ui.Date(p.EndDate)}",$"Общий статус: {p.StatusName}",$"Статус услуги: {p.ServiceStatusName}",$"Сотрудник: {p.CreatedByName ?? "—"}",$"Создано: {Ui.DateTimeValue(p.CreatedAt)}",$"Изменено: {Ui.DateTimeValue(p.UpdatedAt)}" };
        if (p.Deposit is { } d) lines.AddRange(["","Вклад",$"Название: {d.DepositName}",$"Валюта: {d.Currency}",$"Начальная сумма: {Ui.Number(d.InitialAmount)}",$"Ставка: {Ui.Number(d.InterestRate)}%",$"Срок, месяцев: {d.TermMonths}",$"Пополнение: {(d.ReplenishmentAllowed ? "Разрешено" : "Нет")}",$"Капитализация: {d.CapitalizationName}",$"Лицо, оформившее вклад: {d.RepresentativeName ?? "—"}",$"Сотрудник оформления: {d.OpenedByName ?? "—"}"]);
        if (p.Card is { } c) lines.AddRange(["","Платёжная карточка",$"Тип: {c.CardTypeName}",$"Платёжная система: {c.PaymentSystem}",$"Держатель: {c.CardholderName}",$"Ребёнок: {c.RelatedChildName}",$"Представитель: {c.RelatedParentName ?? "—"}",$"Срок действия: {Ui.Date(c.ExpirationDate)}",$"Срок, месяцев: {c.TermMonths?.ToString() ?? "—"}"]);
        if (p.Insurance is { } i) lines.AddRange(["","Страхование",$"Программа: {i.InsuranceProgram}",$"Законный представитель: {i.RepresentativeName}",$"Сумма защиты: {Ui.Number(i.CoverageAmount)} BYN",$"Стоимость: {Ui.Number(i.InsurancePremium)} BYN",$"Начало: {Ui.Date(i.StartDate)}",$"Окончание: {Ui.Date(i.EndDate)}"]);
        if (p.Gift is { } g) lines.AddRange(["","Подарок",$"Название: {g.GiftName}",$"Возрастная категория: {g.AgeCategory}",$"Дата выдачи: {Ui.Date(g.GiftDate)}",$"Сотрудник: {g.IssuedByName ?? "—"}",$"Статус: {g.StatusName}"]);
        if (p.Warnings.Count>0) { lines.Add(""); lines.AddRange(p.Warnings); }
        lines.Add(""); lines.Add("Учебный учёт. Настоящие реквизиты, операции и выплаты не выполняются."); text.Lines=lines.ToArray(); Controls.Add(text);
    }
}

internal sealed class ClientHistoryForm : Form
{
    public ClientHistoryForm(string title,IReadOnlyList<ClientProductHistoryDto> data)
    {
        Text="История — "+title; StartPosition=FormStartPosition.CenterParent; MinimumSize=new Size(650,420); ClientSize=new Size(760,500); AutoScaleMode=AutoScaleMode.Dpi; Font=new Font("Segoe UI",10F);
        var grid=ClientUi.Grid(); ClientUi.Column(grid,"CreatedAt","Дата",130); ClientUi.Column(grid,"ActionName","Действие",180); ClientUi.Column(grid,"ActorName","Сотрудник",140); ClientUi.Column(grid,"Details","Детали",260);
        grid.CellFormatting+=(_,e)=>{ if (e.Value is DateTime dt) { e.Value=Ui.DateTimeValue(dt); e.FormattingApplied=true; } else if (e.Value is string s && grid.Columns[e.ColumnIndex].DataPropertyName=="Details") { e.Value=AuditLabels.Details(s); e.FormattingApplied=true; } }; grid.DataSource=data; Controls.Add(grid);
    }
}
