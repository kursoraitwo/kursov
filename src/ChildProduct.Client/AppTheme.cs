namespace ChildProduct.Client;

// Theme applies to both embedded pages and modal forms, including controls created after startup.
internal static class AppTheme
{
    private static readonly string PathName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ChildProduct","theme.txt");
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control,object> Seen=new();
    internal static bool Dark { get; private set; }
    internal static void Initialize()
    {
        try { Dark=File.Exists(PathName) && File.ReadAllText(PathName).Trim()=="dark"; } catch (IOException) { } catch (UnauthorizedAccessException) { }
        Application.Idle+=(_,_)=> { foreach (Form form in Application.OpenForms) Track(form); };
    }
    internal static void Toggle()
    {
        Dark=!Dark;
        try { Directory.CreateDirectory(Path.GetDirectoryName(PathName)!); File.WriteAllText(PathName,Dark ? "dark" : "light"); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        foreach (Form form in Application.OpenForms) Apply(form);
    }
    private static void Track(Control control)
    {
        if (Seen.TryGetValue(control,out _)) return;
        Seen.Add(control,new object());
        control.ControlAdded+=(_,e)=> { if (e.Control is { } child) Track(child); };
        ApplyOne(control);
        foreach (Control child in control.Controls) Track(child);
    }
    private static void Apply(Control control) { ApplyOne(control); foreach (Control child in control.Controls) Apply(child); }
    private static void ApplyOne(Control c)
    {
        Color background=Dark ? Color.FromArgb(32,37,45) : SystemColors.Control;
        Color field=Dark ? Color.FromArgb(45,51,61) : SystemColors.Window;
        Color foreground=Dark ? Color.FromArgb(235,239,244) : SystemColors.ControlText;
        c.BackColor=c is TextBoxBase or ComboBox or NumericUpDown or DataGridView ? field : background;
        c.ForeColor=foreground;
        if (c is Button b) { b.UseVisualStyleBackColor=false; b.FlatStyle=FlatStyle.Flat; b.BackColor=Dark ? Color.FromArgb(55,65,78) : Color.FromArgb(232,238,244); }
        if (c is DataGridView grid)
        {
            grid.BackgroundColor=field; grid.EnableHeadersVisualStyles=false;
            grid.DefaultCellStyle.BackColor=field; grid.DefaultCellStyle.ForeColor=foreground;
            grid.DefaultCellStyle.SelectionBackColor=Dark ? Color.FromArgb(48,94,133) : SystemColors.Highlight;
            grid.DefaultCellStyle.SelectionForeColor=Color.White;
            grid.ColumnHeadersDefaultCellStyle.BackColor=background; grid.ColumnHeadersDefaultCellStyle.ForeColor=foreground;
            grid.RowHeadersDefaultCellStyle.BackColor=background; grid.RowHeadersDefaultCellStyle.ForeColor=foreground;
        }
    }
}
