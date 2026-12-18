using System.Globalization;

namespace ChildProduct.Client.Forms;

public sealed class EditorField(string key,string label,EditorKind kind,object? value=null,IEnumerable<Option>? options=null,bool required=false,int maxLength=200)
{
    public string Key { get; }=key;
    public string Label { get; }=label;
    public EditorKind Kind { get; }=kind;
    public object? Value { get; }=value;
    public Option[] Options { get; }=options?.ToArray() ?? [];
    public bool Required { get; }=required;
    public int MaxLength { get; }=maxLength;
    public decimal Minimum { get; init; }
    public decimal Maximum { get; init; }=99999999999999.9999m;
    public int DecimalPlaces { get; init; }=4;
    public static EditorField Text(string key,string label,string? value=null,bool required=false,int maxLength=200) => new(key,label,EditorKind.Text,value,required:required,maxLength:maxLength);
    public static EditorField Password(string key,string label,bool required=false) => new(key,label,EditorKind.Password,required:required,maxLength:128);
    public static EditorField Multi(string key,string label,string? value=null,int maxLength=4000) => new(key,label,EditorKind.Multi,value,maxLength:maxLength);
    public static EditorField Combo(string key,string label,IEnumerable<Option> options,object? value=null,bool required=false) => new(key,label,EditorKind.Combo,value,options,required);
    public static EditorField Bool(string key,string label,bool value=false) => new(key,label,EditorKind.Bool,value);
    public static EditorField Date(string key,string label,DateOnly? value=null,bool required=false) => new(key,label,EditorKind.Date,value,required:required);
    public static EditorField Number(string key,string label,decimal? value=null,int places=4,decimal min=0,decimal max=99999999999999.9999m) => new(key,label,EditorKind.Number,value) { Minimum=min,Maximum=max,DecimalPlaces=places };
    public static EditorField Integer(string key,string label,int? value=null,int min=0,int max=10000) => new(key,label,EditorKind.Integer,value is { } n ? (decimal)n : null) { Minimum=min,Maximum=max,DecimalPlaces=0 };
}

public enum EditorKind { Text,Password,Multi,Combo,Bool,Date,Number,Integer }

public sealed class EditorDialog : Form
{
    private readonly EditorField[] _fields;
    private readonly Dictionary<string,Control> _controls=new();
    public Dictionary<string,object?> Values { get; }=new(StringComparer.Ordinal);

    public EditorDialog(string title,IEnumerable<EditorField> fields)
    {
        _fields=fields.ToArray(); Text=title; StartPosition=FormStartPosition.CenterParent; FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false; MinimizeBox=false; AutoScaleMode=AutoScaleMode.Dpi; ClientSize=new Size(620,Math.Min(720,110+_fields.Sum(f=>f.Kind==EditorKind.Multi ? 90 : 44))); Font=new Font("Segoe UI",10F);
        var panel=new Panel { Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(12) };
        var layout=new TableLayoutPanel { Dock=DockStyle.Top,ColumnCount=2,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(0,0,8,0) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,34)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,66));
        int row=0;
        foreach (EditorField field in _fields)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var label=new Label { Text=field.Label+(field.Required ? " *" : ""),Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Margin=new Padding(0,3,8,3) };
            Control control;
            switch (field.Kind)
            {
                case EditorKind.Combo:
                    var combo=new ComboBox { DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill,Margin=new Padding(0,3,0,3) };
                    combo.Items.AddRange(field.Options);
                    if (field.Value is not null) combo.SelectedItem=field.Options.FirstOrDefault(o=>Equals(o.Value,field.Value));
                    if (combo.SelectedIndex<0) combo.SelectedItem=field.Options.FirstOrDefault(o=>field.Required ? o.Value is not null : o.Value is null) ?? field.Options.FirstOrDefault();
                    control=combo; break;
                case EditorKind.Bool:
                    control=new CheckBox { Checked=field.Value is true,Dock=DockStyle.Fill,Text="Да",Margin=new Padding(0,3,0,3) }; break;
                case EditorKind.Date:
                    var picker=new DateTimePicker { Format=DateTimePickerFormat.Short,ShowCheckBox=!field.Required,Dock=DockStyle.Fill,Margin=new Padding(0,3,0,3) };
                    if (field.Value is DateOnly d) { picker.Value=d.ToDateTime(TimeOnly.MinValue); picker.Checked=true; }
                    else if (field.Value is DateTime dt) { picker.Value=dt; picker.Checked=true; }
                    else picker.Checked=field.Required;
                    control=picker; break;
                case EditorKind.Number:
                    control=new TextBox { Dock=DockStyle.Fill,Margin=new Padding(0,3,0,3),Text=field.Value is decimal amount ? amount.ToString("0.####",CultureInfo.CurrentCulture) : "",MaxLength=24 };
                    break;
                case EditorKind.Integer:
                    var numeric=new NumericUpDown { Dock=DockStyle.Fill,Margin=new Padding(0,3,0,3),Minimum=field.Minimum,Maximum=field.Maximum,DecimalPlaces=field.DecimalPlaces,Increment=1,ThousandsSeparator=false };
                    if (field.Value is decimal dec) numeric.Value=Math.Clamp(dec,field.Minimum,field.Maximum);
                    else if (field.Value is int n) numeric.Value=Math.Clamp(n,field.Minimum,field.Maximum);
                    else numeric.Value=field.Minimum;
                    control=numeric; break;
                default:
                    var box=new TextBox { Dock=DockStyle.Fill,Margin=new Padding(0,3,0,3),Text=field.Value?.ToString() ?? "",MaxLength=field.MaxLength,UseSystemPasswordChar=field.Kind==EditorKind.Password,Multiline=field.Kind==EditorKind.Multi,Height=field.Kind==EditorKind.Multi ? 72 : 28,MinimumSize=field.Kind==EditorKind.Multi ? new Size(0,72) : Size.Empty,ScrollBars=field.Kind==EditorKind.Multi ? ScrollBars.Vertical : ScrollBars.None };
                    control=box; break;
            }
            layout.Controls.Add(label,0,row); layout.Controls.Add(control,1,row); _controls[field.Key]=control; row++;
        }
        panel.Controls.Add(layout);
        var buttons=new FlowLayoutPanel { Dock=DockStyle.Bottom,FlowDirection=FlowDirection.RightToLeft,Height=48,Padding=new Padding(8) };
        var cancel=new Button { Text="Отмена",AutoSize=true,DialogResult=DialogResult.Cancel };
        var save=new Button { Text="Сохранить",AutoSize=true,DialogResult=DialogResult.None };
        save.Click+=(_,_)=>{ try { Save(); } catch (ApiException ex) { Ui.Error(ex); } }; buttons.Controls.Add(cancel); buttons.Controls.Add(save); AcceptButton=save; CancelButton=cancel;
        Controls.Add(panel); Controls.Add(buttons);
    }

    private void Save()
    {
        Values.Clear();
        foreach (EditorField field in _fields)
        {
            Control control=_controls[field.Key]; object? value=control switch
            {
                ComboBox c => (c.SelectedItem as Option)?.Value,
                CheckBox c => c.Checked,
                DateTimePicker c => c.Checked ? DateOnly.FromDateTime(c.Value) : null,
                NumericUpDown c when field.Kind==EditorKind.Integer => (int)c.Value,
                TextBox c when field.Kind==EditorKind.Number => ParseNumber(c.Text,field),
                TextBox c => field.Kind==EditorKind.Password ? c.Text : c.Text.Trim(),
                _ => null
            };
            if (field.Required && (value is null || value is string s && string.IsNullOrWhiteSpace(s))) { Ui.Info($"Заполните поле «{field.Label}»."); control.Focus(); return; }
            Values[field.Key]=value;
        }
        DialogResult=DialogResult.OK; Close();
    }

    private static decimal? ParseNumber(string text,EditorField field)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        if (!decimal.TryParse(text.Trim(),NumberStyles.Number,CultureInfo.CurrentCulture,out decimal value) && !decimal.TryParse(text.Trim(),NumberStyles.Number,CultureInfo.InvariantCulture,out value)) throw new ApiException(400,$"Введите число в поле «{field.Label}».");
        if (value<field.Minimum || value>field.Maximum || decimal.Round(value,field.DecimalPlaces)!=value) throw new ApiException(400,$"Проверьте диапазон и количество знаков в поле «{field.Label}».");
        return value;
    }
}
