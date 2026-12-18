using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class ClientReportsForm : Form
{
    private readonly ApiClient _api;
    private readonly Label _summary;
    private readonly DataGridView _children,_deposits,_cards,_components,_cardDetails,_insurance,_gifts;
    public ClientReportsForm(ApiClient api)
    {
        _api=api; Text="Отчёты по клиентам и комплексному продукту «Детский»"; StartPosition=FormStartPosition.CenterParent; MinimumSize=new Size(900,600); ClientSize=new Size(1080,720); AutoScaleMode=AutoScaleMode.Dpi; Font=new Font("Segoe UI",10F);
        var toolbar=new FlowLayoutPanel { Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(8) }; toolbar.Controls.Add(ClientUi.Button("Обновить отчёт",LoadData)); toolbar.Controls.Add(ClientUi.Button("Экспорт CSV",Export));
        _summary=new Label { Dock=DockStyle.Top,Height=115,Padding=new Padding(12),Text="Загрузка…" };
        var tabs=new TabControl { Dock=DockStyle.Fill };
        _children=ClientUi.Grid(); ClientUi.Column(_children,"ClientName","Ребёнок",170); ClientUi.Column(_children,"Services","Подключённые услуги",270); ClientUi.Column(_children,"Connections","Всего",70); ClientUi.Column(_children,"Active","Активно",70); ClientUi.Column(_children,"Completed","Завершено",80);
        _deposits=ClientUi.Grid(); ClientUi.Column(_deposits,"DepositName","Вклад",220); ClientUi.Column(_deposits,"Currency","Валюта",100); ClientUi.Column(_deposits,"Count","Количество",100);
        _cards=ClientUi.Grid(); ClientUi.Column(_cards,"CardTypeName","Тип карточки",230); ClientUi.Column(_cards,"Count","Количество",100);
        _components=ClientUi.Grid(); ClientUi.Column(_components,"ComponentName","Компонент",220); ClientUi.Column(_components,"ServiceCategoryName","Категория",110); ClientUi.Column(_components,"Children","Дети",65); ClientUi.Column(_components,"LinkedParents","Связанные родители",120); ClientUi.Column(_components,"Total","Всего подключений",100); ClientUi.Column(_components,"Active","Активно",75); ClientUi.Column(_components,"Completed","Завершено",85);
        _cardDetails=ClientUi.Grid(); ClientUi.Column(_cardDetails,"ClientName","Держатель",150); ClientUi.Column(_cardDetails,"CardTypeName","Тип",140); ClientUi.Column(_cardDetails,"RelatedChildName","Ребёнок",130); ClientUi.Column(_cardDetails,"RelatedParentName","Представитель",130); ClientUi.Column(_cardDetails,"ExpirationDate","Срок действия",100); ClientUi.Column(_cardDetails,"StatusName","Статус",100);
        _insurance=ClientUi.Grid(); ClientUi.Column(_insurance,"ClientName","Ребёнок",150); ClientUi.Column(_insurance,"Program","Программа",150); ClientUi.Column(_insurance,"RepresentativeName","Представитель",140); ClientUi.Column(_insurance,"CoverageAmount","Защита",90); ClientUi.Column(_insurance,"Premium","Стоимость",90); ClientUi.Column(_insurance,"StartDate","Начало",95); ClientUi.Column(_insurance,"EndDate","Окончание",95);
        _gifts=ClientUi.Grid(); ClientUi.Column(_gifts,"ClientName","Ребёнок",150); ClientUi.Column(_gifts,"GiftName","Подарок",170); ClientUi.Column(_gifts,"AgeCategory","Категория",110); ClientUi.Column(_gifts,"GiftDate","Дата выдачи",100); ClientUi.Column(_gifts,"IssuedByName","Сотрудник",130);
        Add("Дети с услугами",_children); Add("Вклады по виду и валюте",_deposits); Add("Карточки по типу",_cards); Add("Карточки: детали",_cardDetails); Add("Активное страхование",_insurance); Add("Получившие подарки",_gifts); Add("Использование компонентов",_components);
        Controls.Add(tabs); Controls.Add(_summary); Controls.Add(toolbar); Shown+=async (_,_)=>await Ui.Run(LoadData);
        void Add(string title,DataGridView grid) { var page=new TabPage(title); page.Controls.Add(grid); tabs.TabPages.Add(page); }
    }
    private async Task Export() { using var dialog=new SaveFileDialog { Title="Экспорт отчёта по клиентам",Filter="CSV (*.csv)|*.csv",FileName=$"child-clients-report-{DateTime.UtcNow:yyyyMMdd}.csv" }; if (dialog.ShowDialog(this)!=DialogResult.OK) return; (byte[] bytes,_)=await _api.Download("api/reports/clients/export"); await File.WriteAllBytesAsync(dialog.FileName,bytes); Ui.Info("Отчёт сохранён."); }

    private async Task LoadData()
    {
        var r=await _api.Get<ClientReportDto>("api/reports/clients");
        _summary.Text=$"Дети: {r.Children}; родители: {r.Parents}; связанные родители: {r.LinkedParents}; дети с услугами: {r.ChildrenWithServices.Count}.\nВклады: {r.Deposits}; карточки: {r.Cards}; страхование: {r.InsurancePrograms}; действующее страхование: {r.ActiveInsurance}; дети, получившие подарки: {r.GiftChildren}.\nПодключения: активные {r.ActiveConnections}, завершённые {r.CompletedConnections}, приостановленные {r.SuspendedConnections}.";
        _children.DataSource=r.ChildrenWithServices; _deposits.DataSource=r.DepositsByKind; _cards.DataSource=r.CardsByType; _components.DataSource=r.Components; _cardDetails.DataSource=r.CardConnections; _insurance.DataSource=r.ActiveInsuranceRows; _gifts.DataSource=r.GiftRecipients;
    }
}
