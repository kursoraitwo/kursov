using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class MainForm : Form
{
    private readonly ApiClient _api;
    private readonly Panel _content;
    private readonly Label _status;
    public bool LoggedOut { get; private set; }

    public MainForm(ApiClient api)
    {
        _api=api; Text="Детский — управление комплексным банковским продуктом"; StartPosition=FormStartPosition.CenterScreen; ClientSize=new Size(1200,740); MinimumSize=new Size(960,620); AutoScaleMode=AutoScaleMode.Dpi; Font=new Font("Segoe UI",10F);
        var header=new Panel { Dock=DockStyle.Top,Height=74,BackColor=Color.FromArgb(20,75,115) };
        var title=new Label { Text="Детский",Font=new Font("Segoe UI",23F,FontStyle.Bold),ForeColor=Color.White,AutoSize=true,Location=new Point(18,12) };
        var user=new Label { Text=$"{api.User?.FullName} · {api.User?.RoleName ?? Roles.Label(api.User?.RoleCode ?? "")}",ForeColor=Color.White,AutoSize=true,Anchor=AnchorStyles.Top|AnchorStyles.Right,Location=new Point(660,26) };
        header.Controls.Add(title); header.Controls.Add(user);
        var navigation=new Panel { Dock=DockStyle.Left,Width=210,BackColor=Color.FromArgb(237,243,248),Padding=new Padding(8) };
        var nav=new FlowLayoutPanel { Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true };
        Nav("Продукт",()=>new ProductsForm(api)); Nav("Компоненты",()=>new ComponentsForm(api)); Nav("Клиенты",()=>new ClientsForm(api)); Nav("Задачи",()=>new TasksForm(api));
        Nav("Отчёты по клиентам",()=>new ClientReportsForm(api),Ui.HasRole(api,Roles.Head,Roles.Analyst,Roles.ProductManager));
        Nav("Пользователи",()=>new UsersForm(api),Ui.HasRole(api,Roles.Admin)); Nav("Роли",()=>new RolesForm(api),Ui.HasRole(api,Roles.Admin)); Nav("Справочники",()=>new DictionariesForm(api),Ui.HasRole(api,Roles.Admin)); Nav("Журнал действий",()=>new AuditLogsForm(api),Ui.HasRole(api,Roles.Admin));
        var theme=new Button { Text=AppTheme.Dark ? "Светлая тема" : "Тёмная тема",Width=185,Height=38,Margin=new Padding(3) }; theme.Click+=(_,_)=>{ AppTheme.Toggle(); theme.Text=AppTheme.Dark ? "Светлая тема" : "Тёмная тема"; }; nav.Controls.Add(theme);
        var password=new Button { Text="Сменить пароль",Width=185,Height=38,Margin=new Padding(3) }; password.Click+=async (_,_)=>await Ui.Run(ChangePassword); nav.Controls.Add(password);
        var logout=new Button { Text="Выйти",Width=185,Height=38,Margin=new Padding(3) }; logout.Click+=async (_,_)=>await Ui.Run(Logout); nav.Controls.Add(logout);
        navigation.Controls.Add(nav);
        _content=new Panel { Dock=DockStyle.Fill,Padding=new Padding(8),BackColor=Color.White };
        _status=new Label { Dock=DockStyle.Bottom,Height=28,Padding=new Padding(10,5,0,0),Text="Готово",BackColor=Color.FromArgb(237,243,248) };
        Controls.Add(_content); Controls.Add(navigation); Controls.Add(header); Controls.Add(_status);
        Shown+=(_,_)=>Open(Ui.HasRole(api,Roles.Admin) ? new UsersForm(api) : new ProductsForm(api));

        void Nav(string text,Func<Form> factory,bool allowed=true) { var button=new Button { Text=text,Width=185,Height=38,Margin=new Padding(3),TextAlign=ContentAlignment.MiddleLeft,Enabled=allowed }; button.Click+=(_,_)=>Open(factory()); nav.Controls.Add(button); }
    }

    private void Open(Form form)
    {
        while (_content.Controls.Count>0) { Control old=_content.Controls[0]; _content.Controls.Remove(old); old.Dispose(); }
        form.TopLevel=false; form.FormBorderStyle=FormBorderStyle.None; form.Dock=DockStyle.Fill; form.MinimumSize=Size.Empty; _content.Controls.Add(form); form.Show(); _status.Text=form.Text;
    }

    private async Task ChangePassword()
    {
        using var dialog=new EditorDialog("Смена пароля",[EditorField.Password("oldPassword","Текущий пароль",true),EditorField.Password("newPassword","Новый пароль",true)]);
        if (dialog.ShowDialog(this)!=DialogResult.OK) return;
        await _api.NoContent(HttpMethod.Post,"api/auth/change-password",dialog.Values); Ui.Info("Пароль изменён. Войдите заново."); _api.ClearSession(); LoggedOut=true; Close();
    }

    private async Task Logout()
    {
        try { await _api.NoContent(HttpMethod.Post,"api/auth/logout"); } finally { _api.ClearSession(); LoggedOut=true; Close(); }
    }
}
