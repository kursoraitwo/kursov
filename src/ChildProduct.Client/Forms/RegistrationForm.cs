using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class RegistrationForm : Form
{
    private readonly ApiClient _api;
    private readonly string _url;
    private readonly TextBox _login,_name,_password,_confirm;
    private readonly Button _save;

    public RegistrationForm(ApiClient api,string url)
    {
        _api=api; _url=url; Text="Регистрация"; StartPosition=FormStartPosition.CenterParent; FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false; MinimizeBox=false; ClientSize=new Size(510,310); AutoScaleMode=AutoScaleMode.Dpi; Font=new Font("Segoe UI",10F);
        var layout=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=2,Padding=new Padding(18) }; layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,38)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,62));
        _login=new TextBox { Dock=DockStyle.Fill,MaxLength=64 }; _name=new TextBox { Dock=DockStyle.Fill,MaxLength=200 }; _password=new TextBox { Dock=DockStyle.Fill,UseSystemPasswordChar=true,MaxLength=128 }; _confirm=new TextBox { Dock=DockStyle.Fill,UseSystemPasswordChar=true,MaxLength=128 };
        layout.Controls.Add(new Label { Text="Логин",Dock=DockStyle.Fill },0,0); layout.Controls.Add(_login,1,0);
        layout.Controls.Add(new Label { Text="ФИО",Dock=DockStyle.Fill },0,1); layout.Controls.Add(_name,1,1);
        layout.Controls.Add(new Label { Text="Пароль",Dock=DockStyle.Fill },0,2); layout.Controls.Add(_password,1,2);
        layout.Controls.Add(new Label { Text="Повтор пароля",Dock=DockStyle.Fill },0,3); layout.Controls.Add(_confirm,1,3);
        _save=new Button { Text="Отправить заявку",AutoSize=true }; _save.Click+=async (_,_)=>await Ui.Run(Register); layout.Controls.Add(_save,1,4);
        var note=new Label { Text="Заявка создаётся как неактивный аналитик. Администратор должен её активировать.",Dock=DockStyle.Bottom,Height=50,Padding=new Padding(18,0,18,0) };
        Controls.Add(layout); Controls.Add(note); AcceptButton=_save;
    }

    private async Task Register()
    {
        if (_password.Text!=_confirm.Text) { Ui.Info("Пароли не совпадают."); return; }
        _api.SetBaseUrl(_url); _save.Enabled=false;
        try
        {
            await _api.Post<object>("api/auth/register",new RegisterRequest { Login=_login.Text.Trim(),FullName=_name.Text.Trim(),Password=_password.Text });
            Ui.Info("Заявка отправлена. Дождитесь активации администратором."); Close();
        }
        finally { _save.Enabled=true; }
    }
}
