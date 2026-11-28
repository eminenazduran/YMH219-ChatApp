using YMH219.ChatApp.UI.Forms;

namespace YMH219.ChatApp;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            MessageBox.Show(
                $"Beklenmeyen bir uygulama hatası oluştu:\n{e.Exception.Message}",
                "YMH219 ChatApp — Hata",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        };

        Form startForm = args.FirstOrDefault()?.ToLowerInvariant() switch
        {
            "--server" => new ServerForm(),
            "--client" => new ClientForm(),
            _ => new LauncherForm()
        };

        Application.Run(startForm);
    }
}
