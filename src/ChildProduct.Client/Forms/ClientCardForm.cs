using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class ClientCardForm : Form
{
    private readonly ApiClient _api;
    private readonly int _id;
    private readonly Label _details;
    private readonly DataGridView _relationships;
    private readonly TabPage _links;
    public ClientCardForm(ApiClient api,ClientDto client,int initialTab=0)
    {
        _api=api; _id=client.ClientId; Text="Карточка клиента — "+client.FullName; StartPosition=FormStartPosition.CenterParent; MinimumSize=new Size(860,590); ClientSize=new Size(980,650); AutoScaleMode=AutoScaleMode.Dpi; Font=new Font("Segoe UI",10F);
        var tabs=new TabControl { Dock=DockStyle.Fill };
        var main=new TabPage("Карточка"); _details=new Label { Dock=DockStyle.Fill,Padding=new Padding(18),Text="Загрузка…" }; main.Controls.Add(_details);
        _links=new TabPage(client.ClientType==ClientCodes.Child ? "Представители" : "Связанные дети");
        _relationships=ClientUi.Grid(); ClientUi.Column(_relationships,"ChildName","Ребёнок",155); ClientUi.Column(_relationships,"ParentName","Родитель / представитель",155); ClientUi.Column(_relationships,"RelationshipTypeName","Тип связи",125); ClientUi.Column(_relationships,"IsLegalRepresentative","Законный представитель",125);
        _relationships.CellFormatting+=(_,e)=>{ if (e.Value is bool b) { e.Value=b ? "Да" : "Нет"; e.FormattingApplied=true; } };
        var toolbar=new FlowLayoutPanel { Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(8) };
        toolbar.Controls.Add(ClientUi.Button("Обновить",LoadData));
        var addLink=ClientUi.Button("Добавить связь",()=>Add(client)); addLink.Enabled=Ui.HasRole(api,Roles.ProductManager); toolbar.Controls.Add(addLink);
        var deleteLink=ClientUi.Button("Удалить связь",Delete); deleteLink.Enabled=Ui.HasRole(api,Roles.ProductManager); toolbar.Controls.Add(deleteLink);
        _links.Controls.Add(_relationships); _links.Controls.Add(toolbar); tabs.TabPages.Add(main); tabs.TabPages.Add(_links);
        if (Ui.HasRole(api,Roles.ProductManager,Roles.Head,Roles.Analyst))
        {
            var services=new TabPage("Комплексный продукт «Детский»"); ClientUi.Embed(services,new ClientProductsForm(api,client.ClientId,client.ClientType)); tabs.TabPages.Add(services);
            if (client.ClientType==ClientCodes.Child) { var gifts=new TabPage("Подарки"); ClientUi.Embed(gifts,new GiftsForm(api,client.ClientId,client.ClientType)); tabs.TabPages.Add(gifts); }
        }
        if (initialTab>=0 && initialTab<tabs.TabPages.Count) tabs.SelectedIndex=initialTab;
        Controls.Add(tabs); Shown+=async (_,_)=>await Ui.Run(LoadData);
    }

    private async Task LoadData()
    {
        var c=await _api.Get<ClientDto>($"api/clients/{_id}");
        _details.Text=$"{c.FullName}\n\nТип: {c.ClientTypeName}\nДата рождения: {Ui.Date(c.BirthDate)}\nТелефон: {c.Phone ?? "—"}\nСтатус: {c.StatusName}\nСоздан: {Ui.DateTimeValue(c.CreatedAt)}\nИзменён: {Ui.DateTimeValue(c.UpdatedAt)}\n\nКомплексный продукт «Детский» — учебный учёт. Вклад, карточки, страхование и подарки доступны в отдельных разделах; реальные банковские операции не выполняются.";
        _relationships.DataSource=await _api.Get<List<ClientRelationshipDto>>($"api/clients/{_id}/relationships");
    }

    private async Task Add(ClientDto current)
    {
        if (current.Status!=ClientCodes.Active) { Ui.Info("Нельзя создавать связь с неактивным клиентом."); return; }
        bool child=current.ClientType==ClientCodes.Child;
        Option[] children=child ? [new Option(current.ClientId,current.FullName)] : await ClientUi.Clients(_api,ClientCodes.Child,true);
        Option[] parents=child ? await ClientUi.Clients(_api,ClientCodes.Parent,true) : [new Option(current.ClientId,current.FullName)];
        using var dialog=new EditorDialog("Добавление связи",[EditorField.Combo("childClientId","Ребёнок",children,child ? current.ClientId : null,true),EditorField.Combo("parentClientId","Родитель / представитель",parents,child ? null : current.ClientId,true),EditorField.Combo("relationshipType","Тип связи",ClientUi.Relationships(),"Mother",true),EditorField.Bool("isLegalRepresentative","Законный представитель",true)]);
        if (dialog.ShowDialog(this)!=DialogResult.OK) return;
        await _api.Post<ClientRelationshipDto>("api/clientrelationships",dialog.Values); await LoadData();
    }

    private async Task Delete()
    {
        if (_relationships.CurrentRow?.DataBoundItem is not ClientRelationshipDto item) return;
        if (!Ui.Confirm($"Удалить связь «{item.ChildName} — {item.ParentName}»?")) return;
        await _api.Delete($"api/clientrelationships/{item.RelationshipId}"); await LoadData();
    }
}
