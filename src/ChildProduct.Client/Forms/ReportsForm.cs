using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class ReportsForm : Form
{
    private readonly ApiClient _api;
    private readonly ComboBox _product;
    private readonly DateTimePicker _from,_to;
    private readonly Button _generate,_export;
    private readonly Label _summary;
    private readonly DataGridView _grid;
    private ReportSummary? _report;

    public ReportsForm(ApiClient api)
    {
        _api=api; Text="Отчёты и эффективность"; Font=new Font("Segoe UI",10F); AutoScaleMode=AutoScaleMode.Dpi; MinimumSize=new Size(720,460);
        var toolbar=new FlowLayoutPanel { Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(8),WrapContents=true };
        _product=new ComboBox { DropDownStyle=ComboBoxStyle.DropDownList,Width=180,Margin=new Padding(2,4,8,2) }; _product.Items.Add(new Option(null,"Все продукты")); _product.SelectedIndex=0;
        _from=new DateTimePicker { Format=DateTimePickerFormat.Short,Width=125,Value=new DateTime(DateTime.Today.Year,DateTime.Today.Month,1) }; _to=new DateTimePicker { Format=DateTimePickerFormat.Short,Width=125,Value=DateTime.Today };
        _generate=new Button { Text="Сформировать",AutoSize=true }; _generate.Click+=async (_,_)=>await Ui.Run(Generate);
        _export=new Button { Text="Экспорт в CSV",AutoSize=true,Enabled=false }; _export.Click+=async (_,_)=>await Ui.Run(Export);
        toolbar.Controls.Add(new Label { Text="Продукт",AutoSize=true,Padding=new Padding(2,7,2,0) }); toolbar.Controls.Add(_product); toolbar.Controls.Add(new Label { Text="С",AutoSize=true,Padding=new Padding(2,7,2,0) }); toolbar.Controls.Add(_from); toolbar.Controls.Add(new Label { Text="По",AutoSize=true,Padding=new Padding(2,7,2,0) }); toolbar.Controls.Add(_to); toolbar.Controls.Add(_generate); toolbar.Controls.Add(_export);
        _summary=new Label { Dock=DockStyle.Top,Height=115,Padding=new Padding(14),Text="Выберите продукт и период, затем нажмите «Сформировать»." };
        _grid=new DataGridView { Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AutoGenerateColumns=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=SystemColors.Window,BorderStyle=BorderStyle.None };
        Column("Name","KPI",170); Column("PeriodStart","Период",95); Column("Unit","Единица",95); Column("Direction","Направление",120); Column("PlanValue","План",90); Column("ActualValue","Факт",90); Column("Variance","Отклонение",95); Column("AchievementPercent","Достижение, %",115);
        _grid.CellFormatting+=(_,e)=>{ if (e.Value is DateOnly d) { e.Value=d.ToString("yyyy-MM"); e.FormattingApplied=true; } else if (e.Value is decimal n) { e.Value=Ui.Number(n); e.FormattingApplied=true; } else if (e.Value is string s && _grid.Columns[e.ColumnIndex].DataPropertyName=="Direction") { e.Value=Statuses.Label(s); e.FormattingApplied=true; } };
        Controls.Add(_grid); Controls.Add(_summary); Controls.Add(toolbar); Shown+=async (_,_)=>await Ui.Run(LoadProducts);
    }

    private void Column(string property,string title,int width) => _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName=property,HeaderText=title,Name=property,FillWeight=width,MinimumWidth=60 });
    private async Task LoadProducts() { var products=await _api.Get<List<ProductDto>>("api/products"); foreach (ProductDto p in products) _product.Items.Add(new Option(p.Id,p.Name)); }

    private async Task Generate()
    {
        DateOnly from=DateOnly.FromDateTime(_from.Value),to=DateOnly.FromDateTime(_to.Value); if (from>to) { Ui.Info("Начало периода не может быть позже конца."); return; }
        _generate.Enabled=false;
        try
        {
            int? product=(_product.SelectedItem as Option)?.Value as int?;
            _report=await _api.Get<ReportSummary>(Ui.Query("api/reports/summary",("productId",product),("from",from),("to",to)));
            _summary.Text=$"Продукт: {_report.ProductName} | Период KPI: {_report.From:dd.MM.yyyy} — {_report.To:dd.MM.yyyy}\nИнициативы: {_report.InitiativesTotal}; утверждено: {_report.InitiativesApproved}; отклонено: {_report.InitiativesRejected}; на согласовании: {_report.InitiativesPending}\nЗадачи: {_report.TasksTotal}; выполнено: {_report.TasksDone}; просрочено: {_report.TasksOverdue}; выполнение: {Ui.Number(_report.TaskCompletionPercent)}%\nОткрытые риски: {_report.RisksOpen}. Итоги инициатив/задач/рисков — по текущему состоянию.";
            _grid.DataSource=_report.Kpis; _export.Enabled=true;
        }
        finally { _generate.Enabled=true; }
    }

    private async Task Export()
    {
        if (_report is null) return;
        using var dialog=new SaveFileDialog { Title="Экспорт отчёта",Filter="CSV (*.csv)|*.csv",FileName=$"child-product-report-{_report.From:yyyyMMdd}-{_report.To:yyyyMMdd}.csv" };
        if (dialog.ShowDialog(this)!=DialogResult.OK) return;
        (byte[] bytes,_)=await _api.Download(Ui.Query("api/reports/export",("productId",_report.ProductId),("from",_report.From),("to",_report.To))); await File.WriteAllBytesAsync(dialog.FileName,bytes); Ui.Info("Отчёт сохранён.");
    }
}
