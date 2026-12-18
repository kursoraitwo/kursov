using System.ComponentModel;
using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public abstract class CrudForm<T> : Form where T:class
{
    protected readonly ApiClient Api;
    protected readonly DataGridView Grid;
    protected readonly TextBox SearchBox;
    protected readonly FlowLayoutPanel Toolbar;
    private readonly Label _count;
    private readonly List<FilterSpec> _filters=[];
    private readonly List<ActionButton> _actions=[];
    private readonly Button _add,_edit,_delete;
    private T[] _all=[];
    private bool _loading;
    protected bool CanCreate { get; set; }
    protected bool CanEdit { get; set; }
    protected bool CanDelete { get; set; }

    protected CrudForm(ApiClient api,string title)
    {
        Api=api; Text=title; AutoScaleMode=AutoScaleMode.Dpi; Font=new Font("Segoe UI",10F); MinimumSize=new Size(720,460); StartPosition=FormStartPosition.CenterParent;
        Toolbar=new FlowLayoutPanel { Dock=DockStyle.Top,AutoSize=true,WrapContents=true,Padding=new Padding(8),MinimumSize=new Size(0,48) };
        _add=Button("Добавить",async _=>await Edit(null)); _edit=Button("Изменить",async item=>await Edit(item)); _delete=Button("Удалить",async item=>await Delete(item));
        var refresh=new Button { Text="Обновить",AutoSize=true,Margin=new Padding(2) }; refresh.Click+=async (_,_)=>await Ui.Run(LoadDataAsync); Toolbar.Controls.Add(refresh);
        Toolbar.Controls.Add(new Label { Text="Поиск:",AutoSize=true,Padding=new Padding(6,8,2,0) }); SearchBox=new TextBox { Width=180,Margin=new Padding(2,4,8,2) }; SearchBox.TextChanged+=(_,_)=>Apply(); Toolbar.Controls.Add(SearchBox);
        Grid=new DataGridView { Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AutoGenerateColumns=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=SystemColors.Window,BorderStyle=BorderStyle.None };
        Grid.SelectionChanged+=(_,_)=>UpdateActions(); Grid.CellDoubleClick+=async (_,e)=>{ if (e.RowIndex>=0 && _edit.Visible && _edit.Enabled) await Ui.Run(()=>Edit(Selected)); };
        Grid.CellFormatting+=(_,e)=>
        {
            if (e.Value is null) return;
            string property=Grid.Columns[e.ColumnIndex].DataPropertyName;
            if (e.RowIndex>=0 && Grid.Rows[e.RowIndex].DataBoundItem is T item && FormatCell(property,e.Value,item) is { } text) { e.Value=text; e.FormattingApplied=true; return; }
            if (property=="Status" && e.Value is string status) { e.Value=Statuses.Label(status); e.FormattingApplied=true; }
            if (property=="Direction" && e.Value is string direction) { e.Value=Statuses.Label(direction); e.FormattingApplied=true; }
            if (property=="IsActive" && e.Value is bool active) { e.Value=active ? "Да" : "Нет"; e.FormattingApplied=true; }
            if (e.Value is DateOnly date) { e.Value=Ui.Date(date); e.FormattingApplied=true; }
            if (e.Value is DateTime dt) { e.Value=Ui.DateTimeValue(dt); e.FormattingApplied=true; }
            if (e.Value is decimal number) { e.Value=Ui.Number(number); e.FormattingApplied=true; }
        };
        _count=new Label { Dock=DockStyle.Bottom,Height=28,Padding=new Padding(10,5,0,0),Text="Готово" };
        Controls.Add(Grid); Controls.Add(Toolbar); Controls.Add(_count); Shown+=async (_,_)=>await Ui.Run(LoadDataAsync);
    }

    protected T? Selected => Grid.CurrentRow?.DataBoundItem as T;
    protected abstract Task<IReadOnlyList<T>> FetchAsync();
    protected abstract long Id(T item);
    protected abstract string SearchText(T item);
    protected virtual Task<IReadOnlyList<EditorField>> FieldsAsync(T? item) => Task.FromResult<IReadOnlyList<EditorField>>([]);
    protected virtual Task SaveAsync(T? item,Dictionary<string,object?> values) => Task.CompletedTask;
    protected virtual Task DeleteAsync(T item) => Task.CompletedTask;
    protected virtual bool CanEditItem(T item) => true;
    protected virtual bool CanDeleteItem(T item) => true;
    protected virtual string? FormatCell(string property,object value,T item) => null;
    protected virtual string DeleteMessage(T item) => "Удалить выбранную запись?";
    protected virtual string EditorTitle(T? item) => item is null ? "Добавление" : "Изменение";

    protected void Column(string property,string title,int width=100) => Grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName=property,HeaderText=title,Name=property,FillWeight=width,MinimumWidth=60 });
    protected void ConfigureActions() { _add.Visible=true; _edit.Visible=true; _delete.Visible=true; UpdateActions(); }

    protected Button Action(string text,Func<T,Task> action,Func<T?,bool>? enabled=null,bool visible=true)
    {
        var button=new Button { Text=text,AutoSize=true,Margin=new Padding(2),Visible=true };
        button.Click+=async (_,_)=>{ if (Selected is { } item) await Ui.Run(()=>action(item)); };
        _actions.Add(new ActionButton(button,enabled,visible)); Toolbar.Controls.Add(button); UpdateActions(); return button;
    }

    private Button Button(string text,Func<T?,Task> action)
    {
        var button=new Button { Text=text,AutoSize=true,Margin=new Padding(2),Visible=false };
        button.Click+=async (_,_)=>await Ui.Run(()=>action(Selected)); Toolbar.Controls.Add(button); return button;
    }

    protected void Filter(string label,Func<T,object?> value,Func<T,string> display,IEnumerable<Option>? options=null,int width=155)
    {
        var combo=new ComboBox { DropDownStyle=ComboBoxStyle.DropDownList,Width=width,Margin=new Padding(2,4,2,2) };
        var filter=new FilterSpec(combo,value,display,options?.ToArray()); _filters.Add(filter);
        combo.Items.Add(new Option(null,"Все")); if (options is not null) combo.Items.AddRange(options.ToArray()); combo.SelectedIndex=0; combo.SelectedIndexChanged+=(_,_)=>Apply();
        Toolbar.Controls.Add(new Label { Text=label,AutoSize=true,Padding=new Padding(6,8,2,0) }); Toolbar.Controls.Add(combo);
    }

    protected async Task LoadDataAsync()
    {
        if (_loading || IsDisposed || Disposing) return;
        _loading=true; _count.Text="Загрузка…";
        try
        {
            long? id=Selected is { } current ? Id(current) : null;
            T[] data=(await FetchAsync()).ToArray();
            if (IsDisposed || Disposing) return;
            _all=data;
            foreach (FilterSpec filter in _filters) filter.Populate(_all);
            Apply();
            if (id is { } selected) foreach (DataGridViewRow row in Grid.Rows) if (row.DataBoundItem is T item && Id(item)==selected) { Grid.CurrentCell=row.Cells[0]; break; }
        }
        catch (ApiException) when (IsDisposed || Disposing) { return; }
        catch (Exception)
        {
            if (!IsDisposed && !Disposing) _count.Text="Не удалось загрузить данные. Нажмите «Обновить».";
            throw;
        }
        finally { _loading=false; }
    }

    private void Apply()
    {
        if (IsDisposed || Disposing) return;
        string search=SearchBox.Text.Trim(); IEnumerable<T> rows=_all;
        if (search.Length>0) rows=rows.Where(i=>SearchText(i).Contains(search,StringComparison.CurrentCultureIgnoreCase));
        foreach (FilterSpec filter in _filters) if (filter.Combo.SelectedItem is Option { Value:not null } option) rows=rows.Where(i=>Equals(filter.Value(i),option.Value));
        T[] visible=rows.ToArray(); Grid.DataSource=new BindingList<T>(visible); _count.Text=$"Записей: {visible.Length} из {_all.Length}"; UpdateActions();
    }

    private void UpdateActions()
    {
        if (IsDisposed || Disposing) return;
        T? item=Selected; _add.Enabled=CanCreate; _edit.Enabled=CanEdit && item is not null && CanEditItem(item); _delete.Enabled=CanDelete && item is not null && CanDeleteItem(item);
        foreach (ActionButton action in _actions) action.Button.Enabled=action.Allowed && item is not null && (action.Enabled?.Invoke(item) ?? true);
    }

    private async Task Edit(T? item)
    {
        if (item is null && !CanCreate || item is not null && (!CanEdit || !CanEditItem(item))) return;
        var fields=await FieldsAsync(item); if (fields.Count==0) return;
        using var dialog=new EditorDialog(EditorTitle(item),fields);
        if (dialog.ShowDialog(this)==DialogResult.OK) { await SaveAsync(item,dialog.Values); await LoadDataAsync(); }
    }

    private async Task Delete(T? item)
    {
        if (item is null || !CanDelete || !CanDeleteItem(item) || !Ui.Confirm(DeleteMessage(item))) return;
        await DeleteAsync(item); await LoadDataAsync();
    }

    protected async Task RefreshData() => await LoadDataAsync();

    private sealed class ActionButton(Button button,Func<T?,bool>? enabled,bool allowed) { public Button Button { get; }=button; public Func<T?,bool>? Enabled { get; }=enabled; public bool Allowed { get; }=allowed; }
    private sealed class FilterSpec(ComboBox combo,Func<T,object?> value,Func<T,string> display,Option[]? options)
    {
        public ComboBox Combo { get; }=combo; public Func<T,object?> Value { get; }=value;
        public void Populate(T[] items)
        {
            if (options is not null) return;
            object? selected=(Combo.SelectedItem as Option)?.Value; Combo.Items.Clear(); Combo.Items.Add(new Option(null,"Все"));
            foreach (T item in items.GroupBy(Value).Select(g=>g.First())) { object? key=Value(item); if (key is not null) Combo.Items.Add(new Option(key,display(item))); }
            Combo.SelectedItem=Combo.Items.Cast<Option>().FirstOrDefault(o=>Equals(o.Value,selected)) ?? Combo.Items[0];
        }
    }
}
