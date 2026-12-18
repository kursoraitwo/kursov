using System.Globalization;
using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

internal static class ComponentServiceForm
{
    internal static async Task Show(Form owner,ApiClient api,ComponentDto component)
    {
        var current=await api.Get<ComponentServiceSettingsDto>($"api/components/{component.Id}/service-settings");
        if (!Ui.HasRole(api,Roles.ProductManager))
        {
            var lines=new List<string> { component.Name,"",$"Категория: {current.ServiceCategoryName}",$"Код: {current.ServiceCode ?? "—"}",$"Условия: {current.Conditions}",$"Валюта: {current.Options.Currency ?? "—"}",$"Срок (месяцев): {current.Options.DefaultTermMonths?.ToString() ?? "—"}",$"Минимальная сумма: {ClientUi.FormatDecimal(current.Options.MinAmount)}",$"Ставка: {ClientUi.FormatDecimal(current.Options.DefaultInterestRate)}%",$"Возраст: {current.Options.MinAge?.ToString() ?? "—"}–{current.Options.MaxAge?.ToString() ?? "—"}" };
            if (current.Options.CardType is { } type) lines.Add("Тип карточки: "+ClientCodes.CardTypeLabel(type));
            foreach (var option in current.Options.InsuranceOptions) lines.Add($"Защита: {ClientUi.FormatDecimal(option.CoverageAmount)} BYN; стоимость: {ClientUi.FormatDecimal(option.Premium)} BYN");
            using var view=new Form { Text="Условия услуги",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(650,450),Font=new Font("Segoe UI",10F) }; var box=new TextBox { Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Lines=lines.ToArray() }; view.Controls.Add(box); view.ShowDialog(owner); return;
        }
        var o=current.Options;
        using var dialog=new EditorDialog("Настройки услуги — "+component.Name,[EditorField.Combo("category","Категория",ClientUi.Categories(),current.ServiceCategory,true),EditorField.Text("code","Код услуги",current.ServiceCode,maxLength:64),EditorField.Multi("conditions","Условия",current.Conditions,2000),EditorField.Combo("currency","Валюта",Lookups.Optional(ClientUi.Currency()),o.Currency),EditorField.Integer("term","Срок (месяцев, 0 = не задан)",o.DefaultTermMonths ?? 0,0,1200),EditorField.Number("minimum","Минимальная сумма",o.MinAmount,2,0,9999999999999999.99m),EditorField.Number("rate","Ставка, %",o.DefaultInterestRate,4,0,100),EditorField.Bool("replenish","Пополнение разрешено",o.ReplenishmentAllowed ?? false),EditorField.Combo("capitalization","Капитализация",Lookups.Optional(ClientUi.Capitalization()),o.CapitalizationPeriod),EditorField.Number("minAge","Мин. возраст (пусто = не задан)",o.MinAge is { } minAge ? (decimal)minAge : null,0,0,120),EditorField.Number("maxAge","Макс. возраст (пусто = не задан)",o.MaxAge is { } maxAge ? (decimal)maxAge : null,0,0,120),EditorField.Combo("cardType","Тип карточки",Lookups.Optional(ClientUi.CardTypes()),o.CardType),EditorField.Multi("insuranceOptions","Варианты: защита:стоимость; …",string.Join(";",o.InsuranceOptions.Select(x=>$"{x.CoverageAmount.ToString(CultureInfo.InvariantCulture)}:{x.Premium.ToString(CultureInfo.InvariantCulture)}")),1000)]);
        if (dialog.ShowDialog(owner)!=DialogResult.OK) return;
        var v=dialog.Values;
        var model=new ComponentServiceSettingsSave { ServiceCategory=ClientUi.Str(v,"category"),ServiceCode=string.IsNullOrWhiteSpace(ClientUi.Str(v,"code")) ? null : ClientUi.Str(v,"code"),Conditions=ClientUi.Str(v,"conditions"),Options=new ComponentServiceOptions { Currency=string.IsNullOrWhiteSpace(ClientUi.Str(v,"currency")) ? null : ClientUi.Str(v,"currency"),DefaultTermMonths=ClientUi.OptionalInt(v,"term"),MinAmount=ClientUi.OptionalDecimal(v,"minimum"),DefaultInterestRate=ClientUi.OptionalDecimal(v,"rate"),ReplenishmentAllowed=ClientUi.Bool(v,"replenish"),CapitalizationPeriod=string.IsNullOrWhiteSpace(ClientUi.Str(v,"capitalization")) ? null : ClientUi.Str(v,"capitalization"),MinAge=ClientUi.OptionalInt(v,"minAge"),MaxAge=ClientUi.OptionalInt(v,"maxAge"),CardType=string.IsNullOrWhiteSpace(ClientUi.Str(v,"cardType")) ? null : ClientUi.Str(v,"cardType"),InsuranceOptions=Parse(ClientUi.Str(v,"insuranceOptions")) } };
        await api.Put<ComponentServiceSettingsDto>($"api/components/{component.Id}/service-settings",model); Ui.Info("Настройки услуги сохранены.");
    }

    private static List<InsuranceOption> Parse(string text)
    {
        var result=new List<InsuranceOption>(); if (string.IsNullOrWhiteSpace(text)) return result;
        foreach (string entry in text.Split(';',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries))
        {
            string[] parts=entry.Split(':'); if (parts.Length!=2 || !Number(parts[0],out decimal coverage) || !Number(parts[1],out decimal premium)) throw new ApiException(400,"Варианты страхования: укажите сумма:стоимость; например 3000:40.8;5000:67.");
            result.Add(new InsuranceOption { CoverageAmount=coverage,Premium=premium });
        }
        return result;
    }
    private static bool Number(string text,out decimal value) => decimal.TryParse(text.Trim(),NumberStyles.Number,CultureInfo.InvariantCulture,out value) || decimal.TryParse(text.Trim().Replace('.',','),NumberStyles.Number,CultureInfo.GetCultureInfo("ru-RU"),out value);
}

internal sealed class ComponentClientsForm : CrudForm<ClientDto>
{
    private readonly int _componentId;
    public ComponentClientsForm(ApiClient api,ComponentDto component) : base(api,"Клиенты компонента — "+component.Name)
    {
        _componentId=component.Id; Column("ClientId","№",45); Column("FullName","Клиент",170); Column("ClientTypeName","Тип",110); Column("BirthDate","Дата рождения",110); Column("StatusName","Статус",100);
        Action("Карточка клиента",item=>{ using var card=new ClientCardForm(Api,item); card.ShowDialog(this); return Task.CompletedTask; });
    }
    protected override async Task<IReadOnlyList<ClientDto>> FetchAsync() => await Api.Get<List<ClientDto>>($"api/components/{_componentId}/clients");
    protected override long Id(ClientDto item) => item.ClientId;
    protected override string SearchText(ClientDto item) => $"{item.FullName} {item.ClientTypeName} {item.StatusName}";
}
