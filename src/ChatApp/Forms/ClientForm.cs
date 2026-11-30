using ChatApp.Models;
using ChatApp.Networking;

namespace ChatApp.Forms;

/// <summary>
/// Sohbet istemcisi arayüzü. Kullanıcı adı ile sunucuya bağlanır, genel oda
/// veya seçili kullanıcıya özel mesaj gönderir ve bağlantı hatalarını güvenli şekilde bildirir.
/// </summary>
public class ClientForm : Form
{
    private const string GeneralRoomLabel = "Herkes (Genel Oda)";

    private readonly ChatClient _client = new();
    private readonly List<string> _chatLines = new();

    private readonly TextBox _txtHost;
    private readonly NumericUpDown _numPort;
    private readonly TextBox _txtUsername;
    private readonly Button _btnConnect;
    private readonly Button _btnDisconnect;
    private readonly Label _lblStatus;
    private readonly Panel _errorBanner;
    private readonly Label _lblErrorBanner;
    private readonly ListBox _lstUsers;
    private readonly Label _lblUsersHeader;
    private readonly Label _lblTargetInfo;
    private readonly RichTextBox _rtbMessages;
    private readonly TextBox _txtMessage;
    private readonly Button _btnSend;
    private readonly Button _btnSaveHistory;

    public ChatClient Client => _client;

    public ClientForm(int defaultPort = 5000, string? suggestedUsername = null)
    {
        Text = "YMH219 - TCP Chat İstemcisi (Client)";
        ClientSize = new Size(760, 520);
        MinimumSize = new Size(700, 450);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(245, 247, 250);
        Font = new Font("Segoe UI", 9.5f);

        // --- Üst Bağlantı Paneli ---
        var topPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 84,
            BackColor = Color.FromArgb(30, 41, 59),
            Padding = new Padding(12, 8, 12, 8)
        };

        var lblHost = CreateTopLabel("Sunucu IP:", new Point(12, 14));
        _txtHost = new TextBox
        {
            Text = "127.0.0.1",
            Location = new Point(84, 11),
            Size = new Size(105, 26)
        };

        var lblPort = CreateTopLabel("Port:", new Point(198, 14));
        _numPort = new NumericUpDown
        {
            Minimum = 1024,
            Maximum = 65535,
            Value = defaultPort,
            Location = new Point(236, 11),
            Size = new Size(68, 26)
        };

        var lblUser = CreateTopLabel("Kullanıcı Adı:", new Point(314, 14));
        _txtUsername = new TextBox
        {
            Text = suggestedUsername ?? $"Kullanici{Random.Shared.Next(10, 99)}",
            Location = new Point(404, 11),
            Size = new Size(120, 26)
        };

        _btnConnect = CreateStyledButton("Bağlan", new Point(534, 9), new Size(96, 30), Color.FromArgb(22, 163, 74));
        _btnConnect.Click += BtnConnect_Click;

        _btnDisconnect = CreateStyledButton("Bağlantıyı Kes", new Point(636, 9), new Size(112, 30), Color.FromArgb(220, 38, 38));
        _btnDisconnect.Enabled = false;
        _btnDisconnect.Click += BtnDisconnect_Click;

        _lblStatus = new Label
        {
            Text = "● Durum: Bağlı Değil",
            ForeColor = Color.FromArgb(248, 113, 113),
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(12, 50)
        };

        topPanel.Controls.AddRange(new Control[]
        {
            lblHost, _txtHost, lblPort, _numPort, lblUser, _txtUsername,
            _btnConnect, _btnDisconnect, _lblStatus
        });

        // --- Hata Bildirim Bandı (Uygulamayı kapatmadan kullanıcıyı bilgilendirir) ---
        _errorBanner = new Panel
        {
            Dock = DockStyle.Top,
            Height = 34,
            BackColor = Color.FromArgb(254, 226, 226),
            Visible = false,
            Padding = new Padding(12, 6, 12, 6)
        };
        _lblErrorBanner = new Label
        {
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(153, 27, 27),
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };
        _errorBanner.Controls.Add(_lblErrorBanner);

        // --- Alt Mesaj Gönderme Paneli ---
        var bottomPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 76,
            BackColor = Color.FromArgb(226, 232, 240),
            Padding = new Padding(12, 6, 12, 8)
        };

        _lblTargetInfo = new Label
        {
            Text = "Alıcı: Herkes (Genel Sohbet Odası)",
            Location = new Point(12, 6),
            AutoSize = true,
            Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85)
        };

        _txtMessage = new TextBox
        {
            PlaceholderText = "Mesajınızı yazın ve Enter'a veya 'Mesaj Gönder' butonuna basın...",
            Location = new Point(12, 32),
            Size = new Size(462, 28),
            Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
            Enabled = false
        };
        _txtMessage.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await SendCurrentMessageAsync();
            }
        };

        _btnSend = CreateStyledButton("Mesaj Gönder", new Point(482, 30), new Size(124, 32), Color.FromArgb(37, 99, 235));
        _btnSend.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnSend.Enabled = false;
        _btnSend.Click += async (_, _) => await SendCurrentMessageAsync();

        _btnSaveHistory = CreateStyledButton("Geçmişi Kaydet (.txt)", new Point(612, 30), new Size(136, 32), Color.FromArgb(71, 85, 105));
        _btnSaveHistory.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnSaveHistory.Click += BtnSaveHistory_Click;

        bottomPanel.Controls.AddRange(new Control[]
        {
            _lblTargetInfo, _txtMessage, _btnSend, _btnSaveHistory
        });

        // --- Orta Alan: Sol Katılımcı Listesi + Sağ Mesaj Listesi ---
        var mainPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12)
        };

        var leftPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 195,
            Padding = new Padding(0, 0, 10, 0)
        };

        _lblUsersHeader = new Label
        {
            Text = "Odadaki Kişiler (0)",
            Dock = DockStyle.Top,
            Height = 25,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 41, 59)
        };

        _lstUsers = new ListBox
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.5f)
        };
        _lstUsers.Items.Add(GeneralRoomLabel);
        _lstUsers.SelectedIndex = 0;
        _lstUsers.SelectedIndexChanged += LstUsers_SelectedIndexChanged;

        leftPanel.Controls.Add(_lstUsers);
        leftPanel.Controls.Add(_lblUsersHeader);

        var rightPanel = new Panel { Dock = DockStyle.Fill };

        var lblChatHeader = new Label
        {
            Text = "Sohbet Mesajları",
            Dock = DockStyle.Top,
            Height = 25,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 41, 59)
        };

        _rtbMessages = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(30, 41, 59),
            Font = new Font("Segoe UI", 10f),
            BorderStyle = BorderStyle.FixedSingle
        };

        rightPanel.Controls.Add(_rtbMessages);
        rightPanel.Controls.Add(lblChatHeader);

        mainPanel.Controls.Add(rightPanel);
        mainPanel.Controls.Add(leftPanel);

        Controls.Add(mainPanel);
        Controls.Add(bottomPanel);
        Controls.Add(_errorBanner);
        Controls.Add(topPanel);

        // --- İstemci olayları ---
        _client.PacketReceived += Client_PacketReceived;
        _client.ConnectionStateChanged += Client_ConnectionStateChanged;
        _client.ErrorOccurred += Client_ErrorOccurred;
    }

    public async Task<bool> ConnectProgrammaticallyAsync(string host, int port, string username)
    {
        _txtHost.Text = host;
        _numPort.Value = port;
        _txtUsername.Text = username;
        return await PerformConnectAsync();
    }

    public async Task SendProgrammaticallyAsync(string message, string? directRecipient = null)
    {
        if (!string.IsNullOrWhiteSpace(directRecipient))
        {
            await _client.SendDirectMessageAsync(directRecipient, message);
        }
        else
        {
            await _client.SendBroadcastAsync(message);
        }
    }

    private async void BtnConnect_Click(object? sender, EventArgs e)
    {
        await PerformConnectAsync();
    }

    private async Task<bool> PerformConnectAsync()
    {
        string host = _txtHost.Text.Trim();
        string username = _txtUsername.Text.Trim();

        if (string.IsNullOrWhiteSpace(host))
        {
            ShowError("Lütfen geçerli bir sunucu IP adresi girin.");
            return false;
        }

        if (string.IsNullOrWhiteSpace(username) || username.Length < 2)
        {
            ShowError("Kullanıcı adı en az 2 karakter olmalıdır.");
            return false;
        }

        _errorBanner.Visible = false;
        _btnConnect.Enabled = false;
        _lblStatus.Text = "● Durum: Bağlanıyor...";
        _lblStatus.ForeColor = Color.FromArgb(250, 204, 21);

        bool connected = await _client.ConnectAsync(host, (int)_numPort.Value, username);
        if (!connected)
        {
            _btnConnect.Enabled = true;
            _lblStatus.Text = "● Durum: Bağlı Değil";
            _lblStatus.ForeColor = Color.FromArgb(248, 113, 113);
        }
        else
        {
            Text = $"YMH219 - Chat İstemcisi [{username}]";
            _txtMessage.Focus();
        }
        return connected;
    }

    private async void BtnDisconnect_Click(object? sender, EventArgs e)
    {
        await _client.DisconnectAsync();
    }

    private async Task SendCurrentMessageAsync()
    {
        string content = _txtMessage.Text.Trim();
        if (string.IsNullOrEmpty(content) || !_client.IsConnected)
        {
            return;
        }

        _txtMessage.Clear();

        if (_lstUsers.SelectedIndex > 0 && _lstUsers.SelectedItem is string targetUser)
        {
            await _client.SendDirectMessageAsync(targetUser, content);
        }
        else
        {
            await _client.SendBroadcastAsync(content);
        }

        _txtMessage.Focus();
    }

    private void LstUsers_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_lstUsers.SelectedIndex > 0 && _lstUsers.SelectedItem is string target)
        {
            _lblTargetInfo.Text = $"Alıcı: @{target} (Özel Mesaj)";
            _lblTargetInfo.ForeColor = Color.FromArgb(126, 34, 206);
        }
        else
        {
            _lblTargetInfo.Text = "Alıcı: Herkes (Genel Sohbet Odası)";
            _lblTargetInfo.ForeColor = Color.FromArgb(51, 65, 85);
        }
    }

    private void BtnSaveHistory_Click(object? sender, EventArgs e)
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Sohbet Geçmişini Kaydet",
            Filter = "Metin Dosyası (*.txt)|*.txt",
            FileName = $"sohbet-{_txtUsername.Text.Trim()}-{DateTime.Now:yyyyMMdd-HHmmss}.txt"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            ChatHistoryService.SaveToFile(dialog.FileName, $"YMH219 Sohbet Geçmişi ({_txtUsername.Text.Trim()})", _chatLines);
            AppendMessage($"[{DateTime.Now:HH:mm:ss}] [BİLGİ] Sohbet geçmişi kaydedildi: {dialog.FileName}", Color.FromArgb(22, 101, 52));
        }
        catch (Exception ex)
        {
            ShowError($"Dosya kaydedilemedi: {ex.Message}");
        }
    }

    private void Client_PacketReceived(ChatPacket packet)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(() => Client_PacketReceived(packet));
            return;
        }

        switch (packet.Type)
        {
            case PacketType.UserList:
                UpdateUserList(packet.Users ?? new List<string>());
                break;

            case PacketType.JoinAccepted:
            case PacketType.SystemNotice:
                AppendMessage($"[{packet.FormattedTime}] [{packet.Sender}] {packet.Content}", Color.FromArgb(100, 116, 139), italic: true);
                break;

            case PacketType.DirectMessage:
                AppendMessage(
                    $"[{packet.FormattedTime}] [ÖZEL] {packet.Sender} → {packet.Recipient}: {packet.Content}",
                    Color.FromArgb(126, 34, 206),
                    boldSender: true);
                break;

            case PacketType.BroadcastMessage:
                bool isSelf = string.Equals(packet.Sender, _client.Username, StringComparison.OrdinalIgnoreCase);
                Color msgColor = isSelf ? Color.FromArgb(29, 78, 216) : Color.FromArgb(15, 23, 42);
                AppendMessage($"[{packet.FormattedTime}] {packet.Sender}: {packet.Content}", msgColor, boldSender: true);
                break;
        }
    }

    private void UpdateUserList(List<string> users)
    {
        string? previousSelection = _lstUsers.SelectedItem as string;
        _lblUsersHeader.Text = $"Odadaki Kişiler ({users.Count})";

        _lstUsers.BeginUpdate();
        _lstUsers.Items.Clear();
        _lstUsers.Items.Add(GeneralRoomLabel);
        foreach (string u in users)
        {
            if (!string.Equals(u, _client.Username, StringComparison.OrdinalIgnoreCase))
            {
                _lstUsers.Items.Add(u);
            }
        }

        int idx = previousSelection != null ? _lstUsers.Items.IndexOf(previousSelection) : 0;
        _lstUsers.SelectedIndex = idx >= 0 ? idx : 0;
        _lstUsers.EndUpdate();
    }

    private void Client_ConnectionStateChanged(bool connected, string statusText)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(() => Client_ConnectionStateChanged(connected, statusText));
            return;
        }

        _btnConnect.Enabled = !connected;
        _txtHost.Enabled = !connected;
        _numPort.Enabled = !connected;
        _txtUsername.Enabled = !connected;

        _btnDisconnect.Enabled = connected;
        _txtMessage.Enabled = connected;
        _btnSend.Enabled = connected;

        _lblStatus.Text = $"● Durum: {statusText}";
        _lblStatus.ForeColor = connected ? Color.FromArgb(74, 222, 128) : Color.FromArgb(248, 113, 113);

        if (!connected)
        {
            UpdateUserList(new List<string>());
            AppendMessage($"[{DateTime.Now:HH:mm:ss}] [BAĞLANTI] {statusText}.", Color.FromArgb(180, 83, 9), italic: true);
        }
    }

    private void Client_ErrorOccurred(string errorMessage)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(() => ShowError(errorMessage));
            return;
        }

        ShowError(errorMessage);
    }

    private void ShowError(string errorMessage)
    {
        string singleLine = errorMessage.Replace("\r\n", " ").Replace("\n", " ");
        _lblErrorBanner.Text = $"⚠ {singleLine}";
        _errorBanner.Visible = true;
        AppendMessage($"[{DateTime.Now:HH:mm:ss}] [HATA] {singleLine}", Color.FromArgb(185, 28, 28));
    }

    private void AppendMessage(string line, Color color, bool boldSender = false, bool italic = false)
    {
        _chatLines.Add(line);

        FontStyle style = FontStyle.Regular;
        if (boldSender) style |= FontStyle.Regular;
        if (italic) style |= FontStyle.Italic;

        using var font = new Font("Segoe UI", 9.8f, style);
        _rtbMessages.SelectionStart = _rtbMessages.TextLength;
        _rtbMessages.SelectionLength = 0;
        _rtbMessages.SelectionColor = color;
        _rtbMessages.SelectionFont = font;
        _rtbMessages.AppendText(line + Environment.NewLine);
        _rtbMessages.ScrollToCaret();
    }

    private static Label CreateTopLabel(string text, Point location) => new()
    {
        Text = text,
        ForeColor = Color.White,
        AutoSize = true,
        Location = location
    };

    private static Button CreateStyledButton(string text, Point location, Size size, Color backColor)
    {
        var btn = new Button
        {
            Text = text,
            Location = location,
            Size = size,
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
        if (_client.IsConnected)
        {
            await _client.DisconnectAsync();
        }
        _client.Dispose();
        base.OnFormClosing(e);
    }
}
