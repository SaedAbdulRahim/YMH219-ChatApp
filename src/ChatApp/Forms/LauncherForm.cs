namespace ChatApp.Forms;

/// <summary>
/// Aynı uygulama üzerinden hem Sunucu hem de birden fazla İstemci penceresi
/// açılmasını sağlayan başlangıç ekranı.
/// </summary>
public class LauncherForm : Form
{
    public LauncherForm()
    {
        Text = "YMH219 - İstemci-Sunucu Chat Başlatıcı";
        ClientSize = new Size(480, 330);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(30, 41, 59);
        Font = new Font("Segoe UI", 9.5f);

        var lblTitle = new Label
        {
            Text = "TCP/IP Sohbet Sistemi",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 17f, FontStyle.Bold),
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Bounds = new Rectangle(20, 22, 440, 38)
        };

        var lblSub = new Label
        {
            Text = "Aynı bilgisayarda veya yerel ağda (LAN) sunucu ve birden fazla istemci çalıştırabilirsiniz.",
            ForeColor = Color.FromArgb(203, 213, 225),
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Bounds = new Rectangle(30, 62, 420, 40)
        };

        var btnServer = CreateMenuButton("Sunucu (Server) Penceresi Aç", 118, Color.FromArgb(22, 163, 74));
        btnServer.Click += (_, _) => new ServerForm().Show();

        var btnClient = CreateMenuButton("Yeni İstemci (Client) Penceresi Aç", 176, Color.FromArgb(37, 99, 235));
        btnClient.Click += (_, _) => new ClientForm().Show();

        var btnDemo = CreateMenuButton("Hızlı Test: Sunucu + 2 İstemci Başlat", 234, Color.FromArgb(124, 58, 237));
        btnDemo.Click += (_, _) => LaunchQuickSetup();

        Controls.AddRange(new Control[] { lblTitle, lblSub, btnServer, btnClient, btnDemo });
    }

    private void LaunchQuickSetup()
    {
        var server = new ServerForm { StartPosition = FormStartPosition.Manual, Location = new Point(60, 80) };
        server.Show();
        server.StartListening(5000);

        var client1 = new ClientForm(5000, "Ahmet") { StartPosition = FormStartPosition.Manual, Location = new Point(850, 60) };
        client1.Show();

        var client2 = new ClientForm(5000, "Zeynep") { StartPosition = FormStartPosition.Manual, Location = new Point(850, 420) };
        client2.Show();
    }

    private static Button CreateMenuButton(string text, int y, Color color)
    {
        var btn = new Button
        {
            Text = text,
            Bounds = new Rectangle(55, y, 370, 44),
            FlatStyle = FlatStyle.Flat,
            BackColor = color,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        return btn;
    }
}
