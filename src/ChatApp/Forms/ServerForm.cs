using ChatApp.Models;
using ChatApp.Networking;

namespace ChatApp.Forms;

/// <summary>
/// Sohbet sunucusunun yönetim arayüzü. Bağlı istemcileri gerçek zamanlı listeler,
/// mesaj trafiğini gösterir ve günlükleri dosyaya aktarır.
/// </summary>
public class ServerForm : Form
{
    private readonly ChatServer _server = new();
    private readonly List<string> _logHistory = new();

    private readonly NumericUpDown _numPort;
    private readonly Button _btnStart;
    private readonly Button _btnStop;
    private readonly Button _btnSpawnClient;
    private readonly Label _lblStatus;
    private readonly Label _lblClientHeader;
    private readonly ListView _lvClients;
    private readonly RichTextBox _rtbLog;
    private readonly TextBox _txtAnnouncement;
    private readonly Button _btnAnnounce;
    private readonly Button _btnSaveLog;

    public ChatServer Server => _server;

    public ServerForm()
    {
        Text = "YMH219 - TCP Chat Sunucusu (Server)";
        ClientSize = new Size(860, 540);
        MinimumSize = new Size(780, 460);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(245, 247, 250);
        Font = new Font("Segoe UI", 9.5f);

        // --- Üst Kontrol Paneli (DPI uyumlu FlowLayout) ---
        var topPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 58,
            BackColor = Color.FromArgb(30, 41, 59),
            Padding = new Padding(12, 10, 12, 10)
        };

        var topFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            WrapContents = false,
            BackColor = Color.Transparent
        };

        var lblPort = new Label
        {
            Text = "Port:",
            ForeColor = Color.White,
            AutoSize = true,
            Margin = new Padding(0, 7, 4, 0)
        };

        _numPort = new NumericUpDown
        {
            Minimum = 1024,
            Maximum = 65535,
            Value = 5000,
            Width = 76,
            Margin = new Padding(0, 4, 10, 0)
        };

        _btnStart = CreateStyledButton("Sunucuyu Başlat", new Size(138, 34), Color.FromArgb(22, 163, 74));
        _btnStart.Click += BtnStart_Click;

        _btnStop = CreateStyledButton("Durdur", new Size(88, 34), Color.FromArgb(220, 38, 38));
        _btnStop.Enabled = false;
        _btnStop.Click += BtnStop_Click;

        _lblStatus = new Label
        {
            Text = "● Durum: Kapalı",
            ForeColor = Color.FromArgb(248, 113, 113),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(10, 7, 0, 0)
        };

        topFlow.Controls.AddRange(new Control[] { lblPort, _numPort, _btnStart, _btnStop, _lblStatus });

        _btnSpawnClient = CreateStyledButton("+ Yeni İstemci Aç", new Size(148, 34), Color.FromArgb(37, 99, 235));
        _btnSpawnClient.Dock = DockStyle.Right;
        _btnSpawnClient.Click += (_, _) => new ClientForm((int)_numPort.Value).Show();

        topPanel.Controls.Add(topFlow);
        topPanel.Controls.Add(_btnSpawnClient);

        // --- Alt Duyuru ve Kayıt Paneli (DPI uyumlu TableLayout) ---
        var bottomTable = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 52,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Color.FromArgb(226, 232, 240),
            Padding = new Padding(10, 8, 10, 8)
        };
        bottomTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        bottomTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bottomTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _txtAnnouncement = new TextBox
        {
            PlaceholderText = "Tüm bağlı istemcilere sunucu duyurusu yazın...",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 3, 8, 0)
        };
        _txtAnnouncement.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await SendAnnouncementAsync();
            }
        };

        _btnAnnounce = CreateStyledButton("Duyuru Gönder", new Size(132, 32), Color.FromArgb(79, 70, 229));
        _btnAnnounce.Enabled = false;
        _btnAnnounce.Click += async (_, _) => await SendAnnouncementAsync();

        _btnSaveLog = CreateStyledButton("Günlüğü Kaydet (.txt)", new Size(158, 32), Color.FromArgb(71, 85, 105));
        _btnSaveLog.Margin = new Padding(6, 1, 0, 1);
        _btnSaveLog.Click += BtnSaveLog_Click;

        bottomTable.Controls.Add(_txtAnnouncement, 0, 0);
        bottomTable.Controls.Add(_btnAnnounce, 1, 0);
        bottomTable.Controls.Add(_btnSaveLog, 2, 0);

        // --- Orta Bölme: Sol İstemci Listesi + Sağ Günlük ---
        var mainContainer = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12)
        };

        var leftPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 330,
            Padding = new Padding(0, 0, 10, 0)
        };

        _lblClientHeader = new Label
        {
            Text = "Bağlı İstemciler (0)",
            Dock = DockStyle.Top,
            Height = 26,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 41, 59)
        };

        _lvClients = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            GridLines = true,
            BackColor = Color.White
        };
        _lvClients.Columns.Add("Kullanıcı Adı", 98);
        _lvClients.Columns.Add("IP:Port", 136);
        _lvClients.Columns.Add("Saat", 76);

        leftPanel.Controls.Add(_lvClients);
        leftPanel.Controls.Add(_lblClientHeader);

        var rightPanel = new Panel { Dock = DockStyle.Fill };

        var lblLogHeader = new Label
        {
            Text = "Sunucu Olay ve Mesaj Günlüğü",
            Dock = DockStyle.Top,
            Height = 26,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 41, 59)
        };

        _rtbLog = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BackColor = Color.FromArgb(15, 23, 42),
            ForeColor = Color.FromArgb(226, 232, 240),
            Font = new Font("Consolas", 9.5f),
            BorderStyle = BorderStyle.None
        };

        rightPanel.Controls.Add(_rtbLog);
        rightPanel.Controls.Add(lblLogHeader);

        mainContainer.Controls.Add(rightPanel);
        mainContainer.Controls.Add(leftPanel);

        Controls.Add(mainContainer);
        Controls.Add(bottomTable);
        Controls.Add(topPanel);

        // --- Sunucu olay abonelikleri ---
        _server.LogGenerated += Server_LogGenerated;
        _server.ClientsUpdated += Server_ClientsUpdated;
        _server.RunningStateChanged += Server_RunningStateChanged;

        AppendLogLine($"[{DateTime.Now:HH:mm:ss}] Sunucu hazır. Başlatmak için portu seçip 'Sunucuyu Başlat' butonuna tıklayın.");
    }

    public void StartListening(int? overridePort = null)
    {
        if (overridePort.HasValue)
        {
            _numPort.Value = overridePort.Value;
        }
        BtnStart_Click(this, EventArgs.Empty);
    }

    private void BtnStart_Click(object? sender, EventArgs e)
    {
        try
        {
            _server.Start((int)_numPort.Value);
        }
        catch (Exception ex)
        {
            AppendLogLine($"[{DateTime.Now:HH:mm:ss}] [HATA] Sunucu başlatılamadı: {ex.Message}");
            MessageBox.Show(
                $"Sunucu {_numPort.Value} portunda başlatılamadı.\nPort başka bir uygulama tarafından kullanılıyor olabilir.\n\nDetay: {ex.Message}",
                "Sunucu Başlatma Hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    private async void BtnStop_Click(object? sender, EventArgs e)
    {
        _btnStop.Enabled = false;
        await _server.StopAsync();
    }

    private async Task SendAnnouncementAsync()
    {
        string text = _txtAnnouncement.Text.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        _txtAnnouncement.Clear();
        await _server.BroadcastServerAnnouncementAsync(text);
    }

    private void BtnSaveLog_Click(object? sender, EventArgs e)
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Sunucu Günlüğünü Kaydet",
            Filter = "Metin Dosyası (*.txt)|*.txt",
            FileName = $"sunucu-gunlugu-{DateTime.Now:yyyyMMdd-HHmmss}.txt"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            ChatHistoryService.SaveToFile(dialog.FileName, "YMH219 Chat Sunucu Günlüğü", _logHistory);
            AppendLogLine($"[{DateTime.Now:HH:mm:ss}] Günlük dosyaya kaydedildi: {dialog.FileName}");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Dosya kaydedilemedi: {ex.Message}", "Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void Server_LogGenerated(string line)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(() => AppendLogLine(line));
            return;
        }

        AppendLogLine(line);
    }

    private void AppendLogLine(string line)
    {
        _logHistory.Add(line);
        Color color = Color.FromArgb(226, 232, 240);
        if (line.Contains("[+]")) color = Color.FromArgb(74, 222, 128);
        else if (line.Contains("[-]")) color = Color.FromArgb(251, 146, 60);
        else if (line.Contains("[ÖZEL]")) color = Color.FromArgb(192, 132, 252);
        else if (line.Contains("[HATA]")) color = Color.FromArgb(248, 113, 113);
        else if (line.Contains("[DUYURU]")) color = Color.FromArgb(250, 204, 21);

        _rtbLog.SelectionStart = _rtbLog.TextLength;
        _rtbLog.SelectionLength = 0;
        _rtbLog.SelectionColor = color;
        _rtbLog.AppendText(line + Environment.NewLine);
        _rtbLog.ScrollToCaret();
    }

    private void Server_ClientsUpdated(IReadOnlyList<ConnectedClientInfo> clients)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(() => Server_ClientsUpdated(clients));
            return;
        }

        _lblClientHeader.Text = $"Bağlı İstemciler ({clients.Count})";
        _lvClients.BeginUpdate();
        _lvClients.Items.Clear();
        foreach (var c in clients)
        {
            var item = new ListViewItem(c.Username);
            item.SubItems.Add(c.EndPoint);
            item.SubItems.Add(c.ConnectedAtFormatted);
            _lvClients.Items.Add(item);
        }
        _lvClients.EndUpdate();
    }

    private void Server_RunningStateChanged(bool running)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(() => Server_RunningStateChanged(running));
            return;
        }

        _btnStart.Enabled = !running;
        _numPort.Enabled = !running;
        _btnStop.Enabled = running;
        _btnAnnounce.Enabled = running;

        _lblStatus.Text = running ? $"● Durum: Aktif (Port {_server.Port})" : "● Durum: Kapalı";
        _lblStatus.ForeColor = running ? Color.FromArgb(74, 222, 128) : Color.FromArgb(248, 113, 113);
    }

    private static Button CreateStyledButton(string text, Size size, Color backColor)
    {
        var btn = new Button
        {
            Text = text,
            Size = size,
            Margin = new Padding(0, 1, 6, 1),
            FlatStyle = FlatStyle.Flat,
            BackColor = backColor,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        return btn;
    }

    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        if (_server.IsRunning)
        {
            await _server.StopAsync();
        }
        _server.Dispose();
        base.OnFormClosing(e);
    }
}
