using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class ClientsForm : CrudForm<ClientDto>
{
    public ClientsForm(ApiClient api) : base(api,"Клиенты")
    {
        CanCreate=CanEdit=Ui.HasRole(api,Roles.ProductManager); ConfigureActions();
        Column("ClientId","№",45); Column("LastName","Фамилия",125); Column("FirstName","Имя",105); Column("BirthDate","Дата рождения",110); Column("ClientTypeName","Тип",105); Column("Phone","Телефон",125); Column("StatusName","Статус",95);
        Filter("Тип",c=>c.ClientType,c=>c.ClientTypeName,ClientUi.Types()); Filter("Статус",c=>c.Status,c=>c.StatusName,ClientUi.ClientStatuses());
        Action("Карточка клиента",item=>{ using var card=new ClientCardForm(Api,item); card.ShowDialog(this); return Task.CompletedTask; });
        Action("Представители / связи",item=>{ using var card=new ClientCardForm(Api,item,1); card.ShowDialog(this); return Task.CompletedTask; });
        Action("Деактивировать",async item=>{ if (!Ui.Confirm($"Деактивировать клиента «{item.FullName}»? История и подключения сохранятся.")) return; await Api.Patch<ClientDto>($"api/clients/{item.ClientId}/status",new ClientStatusRequest { Status=ClientCodes.Inactive }); await RefreshData(); },item=>item?.Status==ClientCodes.Active,Ui.HasRole(api,Roles.ProductManager));
        Action("Активировать",async item=>{ await Api.Patch<ClientDto>($"api/clients/{item.ClientId}/status",new ClientStatusRequest { Status=ClientCodes.Active }); await RefreshData(); },item=>item?.Status==ClientCodes.Inactive,Ui.HasRole(api,Roles.ProductManager));
        {
            bool canViewServices=Ui.HasRole(api,Roles.ProductManager,Roles.Head,Roles.Analyst);
            var services=new Button { Text="Все услуги",AutoSize=true,Margin=new Padding(2) }; services.Click+=(_,_)=>{ using var form=new ClientProductsForm(Api); form.ShowDialog(this); }; services.Enabled=canViewServices; Toolbar.Controls.Add(services);
            var deposits=new Button { Text="Вклады",AutoSize=true,Margin=new Padding(2) }; deposits.Click+=(_,_)=>{ using var form=new ClientProductsForm(Api,category:ClientCodes.Deposit); form.ShowDialog(this); }; deposits.Enabled=canViewServices; Toolbar.Controls.Add(deposits);
            var cards=new Button { Text="Карточки",AutoSize=true,Margin=new Padding(2) }; cards.Click+=(_,_)=>{ using var form=new ClientProductsForm(Api,category:ClientCodes.Card); form.ShowDialog(this); }; cards.Enabled=canViewServices; Toolbar.Controls.Add(cards);
            var insurance=new Button { Text="Страхование",AutoSize=true,Margin=new Padding(2) }; insurance.Click+=(_,_)=>{ using var form=new ClientProductsForm(Api,category:ClientCodes.Insurance); form.ShowDialog(this); }; insurance.Enabled=canViewServices; Toolbar.Controls.Add(insurance);
            var gifts=new Button { Text="Подарки",AutoSize=true,Margin=new Padding(2) }; gifts.Click+=(_,_)=>{ using var form=new GiftsForm(Api); form.ShowDialog(this); }; gifts.Enabled=canViewServices; Toolbar.Controls.Add(gifts);
        }
    }
    protected override async Task<IReadOnlyList<ClientDto>> FetchAsync() => await Api.Get<List<ClientDto>>("api/clients");
    protected override long Id(ClientDto item) => item.ClientId;
    protected override string SearchText(ClientDto item) => $"{item.LastName} {item.FirstName} {item.FullName} {item.ClientTypeName} {item.StatusName}";
    protected override Task<IReadOnlyList<EditorField>> FieldsAsync(ClientDto? item) => Task.FromResult<IReadOnlyList<EditorField>>([EditorField.Text("lastName","Фамилия",item?.LastName,true,100),EditorField.Text("firstName","Имя",item?.FirstName,true,100),EditorField.Date("birthDate","Дата рождения",item?.BirthDate,true),EditorField.Combo("clientType","Тип",ClientUi.Types(),item?.ClientType ?? ClientCodes.Child,true),EditorField.Text("phone","Телефон",item?.Phone,maxLength:30),EditorField.Combo("status","Статус",ClientUi.ClientStatuses(),item?.Status ?? ClientCodes.Active,true)]);
    protected override async Task SaveAsync(ClientDto? item,Dictionary<string,object?> values) { if (item is null) await Api.Post<ClientDto>("api/clients",values); else await Api.Put<ClientDto>($"api/clients/{item.ClientId}",values); }
    protected override string EditorTitle(ClientDto? item) => item is null ? "Добавление клиента" : "Изменение клиента";
}
