using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class LoginForm : Form
{
    private readonly ApiClient _api;
    private readonly TextBox _url,_login,_password;
    private readonly Button _enter,_register;
    private readonly Label _status;

    public LoginForm(ApiClient api)
    {
        _api=api; Text="Детский — вход"; StartPosition=FormStartPosition.CenterScreen; FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false; MinimizeBox=false; ClientSize=new Size(520,390); AutoScaleMode=AutoScaleMode.Dpi; Font=new Font("Segoe UI",10F);
        var title=new Label { Text="Детский",Font=new Font("Segoe UI",24F,FontStyle.Bold),Dock=DockStyle.Top,Height=65,TextAlign=ContentAlignment.MiddleCenter,ForeColor=Color.FromArgb(20,75,115) };
        var subtitle=new Label { Text="Управление банковским продуктом",Dock=DockStyle.Top,Height=28,TextAlign=ContentAlignment.MiddleCenter };
        var layout=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=2,Padding=new Padding(22,12,22,8) }; layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,32)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,68));
        _url=new TextBox { Text=api.BaseUrl,Dock=DockStyle.Fill }; _login=new TextBox { Dock=DockStyle.Fill,MaxLength=64 }; _password=new TextBox { Dock=DockStyle.Fill,UseSystemPasswordChar=true,MaxLength=128 };
        layout.Controls.Add(new Label { Text="Адрес API",TextAlign=ContentAlignment.MiddleLeft,Dock=DockStyle.Fill },0,0); layout.Controls.Add(_url,1,0);
        layout.Controls.Add(new Label { Text="Логин",TextAlign=ContentAlignment.MiddleLeft,Dock=DockStyle.Fill },0,1); layout.Controls.Add(_login,1,1);
        layout.Controls.Add(new Label { Text="Пароль",TextAlign=ContentAlignment.MiddleLeft,Dock=DockStyle.Fill },0,2); layout.Controls.Add(_password,1,2);
        var buttons=new FlowLayoutPanel { Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft };
        _enter=new Button { Text="Войти",AutoSize=true,BackColor=Color.FromArgb(20,75,115),ForeColor=Color.White,FlatStyle=FlatStyle.Flat }; _enter.Click+=async (_,_)=>await Ui.Run(Login);
        _register=new Button { Text="Регистрация",AutoSize=true }; _register.Click+=(_,_)=>{ using var form=new RegistrationForm(_api,_url.Text); form.ShowDialog(this); };
        buttons.Controls.Add(_enter); buttons.Controls.Add(_register); layout.Controls.Add(buttons,1,3);
        _status=new Label { Dock=DockStyle.Bottom,Height=44,TextAlign=ContentAlignment.MiddleCenter,ForeColor=Color.DimGray,Text="Для демонстрации используйте учётные записи из README.md." };
        Controls.Add(layout); Controls.Add(subtitle); Controls.Add(title); Controls.Add(_status); AcceptButton=_enter; Shown+=(_,_)=>_login.Focus();
    }

    private async Task Login()
    {
        if (string.IsNullOrWhiteSpace(_login.Text) || string.IsNullOrWhiteSpace(_password.Text)) { Ui.Info("Введите логин и пароль."); return; }
        _enter.Enabled=false; _register.Enabled=false; _status.Text="Подключение…";
        try
        {
            _api.SetBaseUrl(_url.Text);
            LoginResponse session=await _api.Post<LoginResponse>("api/auth/login",new LoginRequest { Login=_login.Text.Trim(),Password=_password.Text });
            _api.SetSession(session); DialogResult=DialogResult.OK; Close();
        }
        finally { _enter.Enabled=true; _register.Enabled=true; _status.Text="Для демонстрации используйте учётные записи из README.md."; }
    }
}
