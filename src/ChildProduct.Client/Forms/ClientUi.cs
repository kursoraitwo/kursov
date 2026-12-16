using System.Globalization;
using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

internal static class ClientUi
{
    internal static Option[] Types() => ClientCodes.ClientTypes.Select(x=>new Option(x,ClientCodes.TypeLabel(x))).ToArray();
    internal static Option[] ClientStatuses() => ClientCodes.ClientStatuses.Select(x=>new Option(x,ClientCodes.StatusLabel(x))).ToArray();
    internal static Option[] Relationships() => ClientCodes.Relationships.Select(x=>new Option(x,ClientCodes.RelationshipLabel(x))).ToArray();
    internal static Option[] Categories() => ClientCodes.Categories.Select(x=>new Option(x,ClientCodes.CategoryLabel(x))).ToArray();
    internal static Option[] ConnectionStatuses() => ClientCodes.ConnectionStatuses.Select(x=>new Option(x,ClientCodes.StatusLabel(x))).ToArray();
    internal static Option[] ServiceStatuses(string category) => ClientCodes.ServiceStatuses(category).Select(x=>new Option(x,ClientCodes.StatusLabel(x,category))).ToArray();
    internal static Option[] CardTypes() => ClientCodes.CardTypes.Select(x=>new Option(x,ClientCodes.CardTypeLabel(x))).ToArray();
    internal static Option[] Capitalization() => ClientCodes.Capitalization.Select(x=>new Option(x,ClientCodes.CapitalizationLabel(x))).ToArray();
    internal static Option[] Currency() => [new Option("BYN","BYN — белорусский рубль"),new Option("RUB","RUB — российский рубль")];
    internal static async Task<Option[]> Clients(ApiClient api,string? type=null,bool activeOnly=false)
    {
        var clients=await api.Get<List<ClientDto>>(Ui.Query("api/clients",("type",type),("status",activeOnly ? ClientCodes.Active : null)));
        return clients.Select(c=>new Option(c.ClientId,$"{c.FullName} · {c.ClientTypeName} · {Ui.Date(c.BirthDate)}"+(c.Status==ClientCodes.Active ? "" : " (неактивен)"))).ToArray();
    }
    internal static Option[] WithCurrent(Option[] options,int? id,string? text) => Lookups.WithCurrent(options,id,text);
    internal static string Str(Dictionary<string,object?> v,string key) => v.TryGetValue(key,out var value) ? value?.ToString() ?? "" : "";
    internal static int Int(Dictionary<string,object?> v,string key) => v.TryGetValue(key,out var value) && value is int n ? n : 0;
    internal static int? OptionalInt(Dictionary<string,object?> v,string key) { if (!v.TryGetValue(key,out var value)) return null; if (value is int n) return n>0 ? n : null; if (value is decimal d && d>=0 && d==decimal.Truncate(d)) return (int)d; return null; }
    internal static decimal Decimal(Dictionary<string,object?> v,string key) => v.TryGetValue(key,out var value) && value is decimal n ? n : 0;
    internal static decimal? OptionalDecimal(Dictionary<string,object?> v,string key) => v.TryGetValue(key,out var value) && value is decimal n ? n : null;
    internal static bool Bool(Dictionary<string,object?> v,string key) => v.TryGetValue(key,out var value) && value is true;
    internal static DateOnly Date(Dictionary<string,object?> v,string key) => v.TryGetValue(key,out var value) && value is DateOnly d ? d : default;
    internal static DateOnly? OptionalDate(Dictionary<string,object?> v,string key) => v.TryGetValue(key,out var value) && value is DateOnly d ? d : null;
    internal static string FormatDecimal(decimal? value) => value?.ToString("0.####",CultureInfo.GetCultureInfo("ru-RU")) ?? "—";

    internal static DataGridView Grid() { var grid=new DataGridView { Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AutoGenerateColumns=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=SystemColors.Window,BorderStyle=BorderStyle.None }; grid.CellFormatting+=(_,e)=>{ if (e.Value is DateOnly d) { e.Value=Ui.Date(d); e.FormattingApplied=true; } else if (e.Value is DateTime dt) { e.Value=Ui.DateTimeValue(dt); e.FormattingApplied=true; } else if (e.Value is decimal n) { e.Value=Ui.Number(n); e.FormattingApplied=true; } }; return grid; }
    internal static void Column(DataGridView grid,string property,string title,int width=100) => grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName=property,HeaderText=title,Name=property,FillWeight=width,MinimumWidth=60 });
    internal static void Embed(TabPage page,Form form) { form.TopLevel=false; form.FormBorderStyle=FormBorderStyle.None; form.Dock=DockStyle.Fill; form.MinimumSize=Size.Empty; page.Controls.Add(form); form.Show(); }
    internal static Button Button(string text,Func<Task> action) { var button=new Button { Text=text,AutoSize=true,Margin=new Padding(3) }; button.Click+=async (_,_)=>await Ui.Run(action); return button; }
}
