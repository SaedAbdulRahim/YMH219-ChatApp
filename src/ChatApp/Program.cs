using ChatApp.Forms;

namespace ChatApp;

internal static class Program
{
    /// <summary>
    /// Uygulamanın giriş noktası. Komut satırı argümanına göre doğrudan
    /// Sunucu (--server) veya İstemci (--client) modunda da başlatılabilir.
    /// </summary>
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        if (args.Length > 0)
        {
            string mode = args[0].Trim().ToLowerInvariant();
            if (mode == "--server")
            {
                Application.Run(new ServerForm());
                return;
            }
            if (mode == "--client")
            {
                Application.Run(new ClientForm());
                return;
            }
        }

        Application.Run(new LauncherForm());
    }
}
