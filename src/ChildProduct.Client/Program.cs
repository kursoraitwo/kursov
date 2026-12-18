using ChildProduct.Client.Forms;

namespace ChildProduct.Client;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        AppTheme.Initialize();
        using var api = new ApiClient();
        while (true)
        {
            using var login = new LoginForm(api);
            if (login.ShowDialog() != DialogResult.OK) break;
            using var main = new MainForm(api);
            Application.Run(main);
            if (!main.LoggedOut) break;
        }
    }
}
