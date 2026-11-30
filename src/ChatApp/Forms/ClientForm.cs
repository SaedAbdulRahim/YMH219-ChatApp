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
        ClientSize = new Size(840, 540);
        MinimumSize = new Size(760, 460);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(245, 247, 250);
        Font = new Font("Segoe UI", 9.5f);

        // --- Üst Bağlantı Paneli (DPI uyumlu FlowLayout) ---
        var topPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 86,
            BackColor = Color.FromArgb(30, 41, 59),
            Padding = new Padding(12, 8, 12, 6)
        };

        var row1 = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            WrapContents = false,
            BackColor = Color.Transparent
        };

        var lblHost = CreateTopLabel("Sunucu IP:");
        _txtHost = new TextBox
        {
            Text = "127.0.0.1",
            Width = 108,
            Margin = new Padding(0, 4, 12, 0)
        };

        var lblPort = CreateTopLabel("Port:");
        _numPort = new NumericUpDown
        {
            Minimum = 1024,
            Maximum = 65535,
            Value = defaultPort,
            Width = 72,
            Margin = new Padding(0, 4, 12, 0)
        };

        var lblUser = CreateTopLabel("Kullanıcı Adı:");
        _txtUsername = new TextBox
        {
            Text = suggestedUsername ?? $"Kullanici{Random.Shared.Next(10, 99)}",
            Width = 122,
            Margin = new Padding(0, 4, 12, 0)
        };

        _btnConnect = CreateStyledButton("Bağlan", new Size(96, 32), Color.FromArgb(22, 163, 74));
        _btnConnect.Click += BtnConnect_Click;

        _btnDisconnect = CreateStyledButton("Bağlantıyı Kes", new Size(128, 32), Color.FromArgb(220, 38, 38));
        _btnDisconnect.Enabled = false;
        _btnDisconnect.Click += BtnDisconnect_Click;

        row1.Controls.AddRange(new Control[]
        {
            lblHost, _txtHost, lblPort, _numPort, lblUser, _txtUsername, _btnConnect, _btnDisconnect
        });

        _lblStatus = new Label
        {
            Text = "● Durum: Bağlı Değil",
            ForeColor = Color.FromArgb(248, 113, 113),
            Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
            Dock = DockStyle.Bottom,
            Height = 26,
            TextAlign = ContentAlignment.MiddleLeft
        };

        topPanel.Controls.Add(_lblStatus);
        topPanel.Controls.Add(row1);

        // --- Hata Bildirim Bandı ---
        _errorBanner = new Panel
        {
            Dock = DockStyle.Top,
            Height = 36,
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

        // --- Alt Mesaj Gönderme Paneli (DPI uyumlu TableLayout) ---
        var bottomPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 78,
            BackColor = Color.FromArgb(226, 232, 240),
            Padding = new Padding(12, 6, 12, 8)
        };

        _lblTargetInfo = new Label
        {
            Text = "Alıcı: Herkes (Genel Sohbet Odası)",
            Dock = DockStyle.Top,
            Height = 22,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85)
        };

        var inputRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1
        };
        inputRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        inputRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        inputRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _txtMessage = new TextBox
        {
            PlaceholderText = "Mesajınızı yazın ve Enter'a veya 'Mesaj Gönder' butonuna basın...",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 5, 8, 0),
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

        _btnSend = CreateStyledButton("Mesaj Gönder", new Size(128, 33), Color.FromArgb(37, 99, 235));
        _btnSend.Enabled = false;
        _btnSend.Click += async (_, _) => await SendCurrentMessageAsync();

        _btnSaveHistory = CreateStyledButton("Geçmişi Kaydet (.txt)", new Size(154, 33), Color.FromArgb(71, 85, 105));
        _btnSaveHistory.Margin = new Padding(6, 2, 0, 1);
        _btnSaveHistory.Click += BtnSaveHistory_Click;

        inputRow.Controls.Add(_txtMessage, 0, 0);
        inputRow.Controls.Add(_btnSend, 1, 0);
        inputRow.Controls.Add(_btnSaveHistory, 2, 0);

        bottomPanel.Controls.Add(inputRow);
        bottomPanel.Controls.Add(_lblTargetInfo);

        // --- Orta Alan: Sol Katılımcı Listesi + Sağ Mesaj Listesi ---
        var mainPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12)
        };

        var leftPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 205,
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
                    Color.FromArgb(126, 34, 206));
                break;

            case PacketType.BroadcastMessage:
                bool isSelf = string.Equals(packet.Sender, _client.Username, StringComparison.OrdinalIgnoreCase);
                Color msgColor = isSelf ? Color.FromArgb(29, 78, 216) : Color.FromArgb(15, 23, 42);
                AppendMessage($"[{packet.FormattedTime}] {packet.Sender}: {packet.Content}", msgColor);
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

    private void AppendMessage(string line, Color color, bool italic = false)
    {
        _chatLines.Add(line);

        FontStyle style = italic ? FontStyle.Italic : FontStyle.Regular;
        using var font = new Font("Segoe UI", 9.8f, style);
        _rtbMessages.SelectionStart = _rtbMessages.TextLength;
        _rtbMessages.SelectionLength = 0;
        _rtbMessages.SelectionColor = color;
        _rtbMessages.SelectionFont = font;
        _rtbMessages.AppendText(line + Environment.NewLine);
        _rtbMessages.ScrollToCaret();
    }

    private static Label CreateTopLabel(string text) => new()
    {
        Text = text,
        ForeColor = Color.White,
        AutoSize = true,
        Margin = new Padding(0, 7, 4, 0)
    };

    private static Button CreateStyledButton(string text, Size size, Color backColor)
    {
        var btn = new Button
        {
            Text = text,
            Size = size,
            Margin = new Padding(0, 2, 6, 1),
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
