using System.Net.Sockets;
using System.Text;
using ChatApp.Models;

namespace ChatApp.Networking;

/// <summary>
/// TcpClient ve StreamReader/StreamWriter kullanarak sohbet sunucusuna
/// asenkron bağlanan istemci sınıfı.
/// </summary>
public class ChatClient : IDisposable
{
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private TcpClient? _tcpClient;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private CancellationTokenSource? _cts;

    public bool IsConnected { get; private set; }
    public string Username { get; private set; } = string.Empty;

    public event Action<ChatPacket>? PacketReceived;
    public event Action<bool, string>? ConnectionStateChanged;
    public event Action<string>? ErrorOccurred;

    public async Task<bool> ConnectAsync(string host, int port, string username)
    {
        if (IsConnected)
        {
            return true;
        }

        CleanupResources();
        _cts = new CancellationTokenSource();

        try
        {
            _tcpClient = new TcpClient();
            using var connectTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(4));
            await _tcpClient.ConnectAsync(host, port, connectTimeout.Token).ConfigureAwait(false);

            NetworkStream stream = _tcpClient.GetStream();
            var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            _reader = new StreamReader(stream, utf8, detectEncodingFromByteOrderMarks: true, bufferSize: 1024, leaveOpen: true);
            _writer = new StreamWriter(stream, utf8, bufferSize: 1024, leaveOpen: true) { AutoFlush = true };

            Username = username.Trim();
            await SendRawAsync(new ChatPacket
            {
                Type = PacketType.Join,
                Sender = Username,
                Content = "Merhaba"
            }).ConfigureAwait(false);

            string? responseLine = await _reader.ReadLineAsync(_cts.Token).ConfigureAwait(false);
            ChatPacket? response = ChatPacket.FromJsonLine(responseLine);

            if (response == null)
            {
                CleanupResources();
                ErrorOccurred?.Invoke("Sunucudan geçerli bir yanıt alınamadı.");
                return false;
            }

            if (response.Type == PacketType.JoinRejected)
            {
                CleanupResources();
                ErrorOccurred?.Invoke(response.Content);
                return false;
            }

            IsConnected = true;
            ConnectionStateChanged?.Invoke(true, $"Bağlı ({host}:{port})");
            PacketReceived?.Invoke(response);

            _ = ReceiveLoopAsync(_cts.Token);
            return true;
        }
        catch (OperationCanceledException)
        {
            CleanupResources();
            ErrorOccurred?.Invoke($"'{host}:{port}' adresindeki sunucuya bağlanırken zaman aşımı oluştu. Sunucunun açık olduğundan emin olun.");
            return false;
        }
        catch (SocketException ex)
        {
            CleanupResources();
            ErrorOccurred?.Invoke($"Sunucuya bağlanılamadı ({host}:{port}).\nDetay: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            CleanupResources();
            ErrorOccurred?.Invoke($"Bağlantı sırasında beklenmeyen hata: {ex.Message}");
            return false;
        }
    }

    public async Task SendBroadcastAsync(string content)
    {
        if (!IsConnected || string.IsNullOrWhiteSpace(content))
        {
            return;
        }

        await SendPacketSafeAsync(new ChatPacket
        {
            Type = PacketType.BroadcastMessage,
            Sender = Username,
            Content = content.Trim()
        }).ConfigureAwait(false);
    }

    public async Task SendDirectMessageAsync(string recipient, string content)
    {
        if (!IsConnected || string.IsNullOrWhiteSpace(recipient) || string.IsNullOrWhiteSpace(content))
        {
            return;
        }

        await SendPacketSafeAsync(new ChatPacket
        {
            Type = PacketType.DirectMessage,
            Sender = Username,
            Recipient = recipient.Trim(),
            Content = content.Trim()
        }).ConfigureAwait(false);
    }

    public async Task DisconnectAsync()
    {
        if (!IsConnected)
        {
            return;
        }

        IsConnected = false;
        try
        {
            await SendRawAsync(new ChatPacket
            {
                Type = PacketType.Disconnect,
                Sender = Username
            }).ConfigureAwait(false);
        }
        catch
        {
            // Soket zaten kapalı olabilir.
        }

        CleanupResources();
        ConnectionStateChanged?.Invoke(false, "Bağlantı kesildi");
    }

    private async Task SendPacketSafeAsync(ChatPacket packet)
    {
        try
        {
            await SendRawAsync(packet).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke($"Mesaj gönderilemedi: {ex.Message}");
            HandleUnexpectedDisconnect("Bağlantı koptu");
        }
    }

    private async Task SendRawAsync(ChatPacket packet)
    {
        if (_writer == null)
        {
            return;
        }

        await _writeLock.WaitAsync().ConfigureAwait(false);
        try
        {
            await _writer.WriteLineAsync(packet.ToJsonLine()).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private async Task ReceiveLoopAsync(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested && _reader != null)
            {
                string? line = await _reader.ReadLineAsync(token).ConfigureAwait(false);
                if (line == null)
                {
                    break;
                }

                ChatPacket? packet = ChatPacket.FromJsonLine(line);
                if (packet != null)
                {
                    PacketReceived?.Invoke(packet);
                }
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (IOException)
        {
            // Karşı taraf bağlantıyı kapattı.
        }
        catch (Exception ex)
        {
            if (IsConnected)
            {
                ErrorOccurred?.Invoke($"Ağ okuma hatası: {ex.Message}");
            }
        }

        if (IsConnected)
        {
            HandleUnexpectedDisconnect("Sunucu bağlantısı sonlandı");
        }
    }

    private void HandleUnexpectedDisconnect(string reason)
    {
        IsConnected = false;
        CleanupResources();
        ConnectionStateChanged?.Invoke(false, reason);
    }

    private void CleanupResources()
    {
        try { _cts?.Cancel(); } catch { }
        try { _tcpClient?.Close(); } catch { }
        try { _reader?.Dispose(); } catch { }
        try { _writer?.Dispose(); } catch { }
        _tcpClient = null;
        _reader = null;
        _writer = null;
    }

    public void Dispose()
    {
        IsConnected = false;
        CleanupResources();
        _writeLock.Dispose();
    }
}
