using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using ChatApp.Models;

namespace ChatApp.Networking;

/// <summary>
/// TcpListener tabanlı çoklu istemci destekli sohbet sunucusu.
/// Genel oda yayını (broadcast) ve kullanıcılar arası özel mesajlaşmayı yönetir.
/// </summary>
public class ChatServer : IDisposable
{
    private sealed class ClientSession : IDisposable
    {
        public required ConnectedClientInfo Info { get; init; }
        public required TcpClient Tcp { get; init; }
        public required StreamReader Reader { get; init; }
        public required StreamWriter Writer { get; init; }
        public SemaphoreSlim WriteLock { get; } = new(1, 1);

        public async Task SendAsync(ChatPacket packet)
        {
            await WriteLock.WaitAsync().ConfigureAwait(false);
            try
            {
                await Writer.WriteLineAsync(packet.ToJsonLine()).ConfigureAwait(false);
            }
            finally
            {
                WriteLock.Release();
            }
        }

        public void Dispose()
        {
            try { Tcp.Close(); } catch { }
            try { Reader.Dispose(); } catch { }
            try { Writer.Dispose(); } catch { }
            WriteLock.Dispose();
        }
    }

    private readonly ConcurrentDictionary<string, ClientSession> _clients = new(StringComparer.OrdinalIgnoreCase);
    private TcpListener? _listener;
    private CancellationTokenSource? _cts;

    public bool IsRunning { get; private set; }
    public int Port { get; private set; }

    public event Action<string>? LogGenerated;
    public event Action<IReadOnlyList<ConnectedClientInfo>>? ClientsUpdated;
    public event Action<bool>? RunningStateChanged;

    public void Start(int port)
    {
        if (IsRunning)
        {
            return;
        }

        _cts = new CancellationTokenSource();
        _listener = new TcpListener(IPAddress.Any, port);
        _listener.Start();

        Port = port;
        IsRunning = true;
        RunningStateChanged?.Invoke(true);
        Log($"Sunucu {port} portunda başlatıldı ve bağlantıları dinliyor.");

        _ = AcceptLoopAsync(_cts.Token);
    }

    public async Task StopAsync()
    {
        if (!IsRunning)
        {
            return;
        }

        IsRunning = false;
        _cts?.Cancel();

        try
        {
            _listener?.Stop();
        }
        catch
        {
            // Dinleyici kapatılırken oluşabilecek soket istisnalarını yut.
        }

        var notice = new ChatPacket
        {
            Type = PacketType.SystemNotice,
            Sender = "SUNUCU",
            Content = "Sunucu kapatıldı."
        };

        foreach (var kvp in _clients)
        {
            try
            {
                await kvp.Value.SendAsync(notice).ConfigureAwait(false);
            }
            catch
            {
                // İstemci zaten kopmuş olabilir.
            }
            kvp.Value.Dispose();
        }

        _clients.Clear();
        NotifyClientsUpdated();
        RunningStateChanged?.Invoke(false);
        Log("Sunucu durduruldu, tüm bağlantılar sonlandırıldı.");
    }

    public async Task BroadcastServerAnnouncementAsync(string message)
    {
        if (!IsRunning || string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        var packet = new ChatPacket
        {
            Type = PacketType.SystemNotice,
            Sender = "SUNUCU DUYURUSU",
            Content = message.Trim(),
            Timestamp = DateTime.Now
        };

        Log($"[DUYURU] {packet.Content}");
        await BroadcastAsync(packet).ConfigureAwait(false);
    }

    private async Task AcceptLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested && _listener != null)
        {
            try
            {
                TcpClient tcp = await _listener.AcceptTcpClientAsync(token).ConfigureAwait(false);
                _ = HandleClientAsync(tcp, token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (SocketException) when (!IsRunning)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (Exception ex)
            {
                Log($"Bağlantı kabul hatası: {ex.Message}");
            }
        }
    }

    private async Task HandleClientAsync(TcpClient tcp, CancellationToken token)
    {
        string endpoint = tcp.Client.RemoteEndPoint?.ToString() ?? "Bilinmiyor";
        ClientSession? session = null;

        try
        {
            NetworkStream stream = tcp.GetStream();
            var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            var reader = new StreamReader(stream, utf8, detectEncodingFromByteOrderMarks: true, bufferSize: 1024, leaveOpen: true);
            var writer = new StreamWriter(stream, utf8, bufferSize: 1024, leaveOpen: true) { AutoFlush = true };

            string? handshakeLine = await reader.ReadLineAsync(token).ConfigureAwait(false);
            ChatPacket? joinPacket = ChatPacket.FromJsonLine(handshakeLine);

            if (joinPacket == null || joinPacket.Type != PacketType.Join || string.IsNullOrWhiteSpace(joinPacket.Sender))
            {
                tcp.Close();
                return;
            }

            string username = joinPacket.Sender.Trim();
            session = new ClientSession
            {
                Info = new ConnectedClientInfo
                {
                    Username = username,
                    EndPoint = endpoint,
                    ConnectedAt = DateTime.Now
                },
                Tcp = tcp,
                Reader = reader,
                Writer = writer
            };

            if (!_clients.TryAdd(username, session))
            {
                await session.SendAsync(new ChatPacket
                {
                    Type = PacketType.JoinRejected,
                    Sender = "SUNUCU",
                    Content = $"'{username}' kullanıcı adı şu anda kullanımda. Lütfen farklı bir ad seçin."
                }).ConfigureAwait(false);
                session.Dispose();
                session = null;
                return;
            }

            await session.SendAsync(new ChatPacket
            {
                Type = PacketType.JoinAccepted,
                Sender = "SUNUCU",
                Content = $"Hoş geldiniz {username}! Sohbet odasına bağlandınız."
            }).ConfigureAwait(false);

            Log($"[+] {username} bağlandı ({endpoint}).");
            NotifyClientsUpdated();
            await BroadcastUserListAsync().ConfigureAwait(false);
            await BroadcastAsync(new ChatPacket
            {
                Type = PacketType.SystemNotice,
                Sender = "SUNUCU",
                Content = $"{username} sohbete katıldı."
            }, excludeUsername: username).ConfigureAwait(false);

            while (!token.IsCancellationRequested)
            {
                string? line = await reader.ReadLineAsync(token).ConfigureAwait(false);
                if (line == null)
                {
                    break;
                }

                ChatPacket? incoming = ChatPacket.FromJsonLine(line);
                if (incoming == null)
                {
                    continue;
                }

                if (incoming.Type == PacketType.Disconnect)
                {
                    break;
                }

                await ProcessIncomingPacketAsync(session, incoming).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal kapanış.
        }
        catch (IOException)
        {
            // İstemci bağlantısı koptu.
        }
        catch (Exception ex)
        {
            Log($"İstemci ({endpoint}) iletişim hatası: {ex.Message}");
        }
        finally
        {
            if (session != null && _clients.TryRemove(session.Info.Username, out _))
            {
                string leftUser = session.Info.Username;
                session.Dispose();
                Log($"[-] {leftUser} ayrıldı ({endpoint}).");
                NotifyClientsUpdated();

                if (IsRunning)
                {
                    await BroadcastUserListAsync().ConfigureAwait(false);
                    await BroadcastAsync(new ChatPacket
                    {
                        Type = PacketType.SystemNotice,
                        Sender = "SUNUCU",
                        Content = $"{leftUser} sohbetten ayrıldı."
                    }).ConfigureAwait(false);
                }
            }
        }
    }

    private async Task ProcessIncomingPacketAsync(ClientSession senderSession, ChatPacket incoming)
    {
        incoming.Sender = senderSession.Info.Username;
        incoming.Timestamp = DateTime.Now;

        if (incoming.Type == PacketType.DirectMessage && !string.IsNullOrWhiteSpace(incoming.Recipient))
        {
            string target = incoming.Recipient.Trim();
            if (_clients.TryGetValue(target, out ClientSession? targetSession))
            {
                Log($"[ÖZEL] {incoming.Sender} -> {targetSession.Info.Username}: {incoming.Content}");
                await targetSession.SendAsync(incoming).ConfigureAwait(false);
                if (!string.Equals(senderSession.Info.Username, targetSession.Info.Username, StringComparison.OrdinalIgnoreCase))
                {
                    await senderSession.SendAsync(incoming).ConfigureAwait(false);
                }
            }
            else
            {
                await senderSession.SendAsync(new ChatPacket
                {
                    Type = PacketType.SystemNotice,
                    Sender = "SUNUCU",
                    Content = $"'{target}' adlı kullanıcı çevrimiçi değil."
                }).ConfigureAwait(false);
            }
            return;
        }

        incoming.Type = PacketType.BroadcastMessage;
        Log($"[GENEL] {incoming.Sender}: {incoming.Content}");
        await BroadcastAsync(incoming).ConfigureAwait(false);
    }

    private async Task BroadcastUserListAsync()
    {
        var users = _clients.Values
            .Select(c => c.Info.Username)
            .OrderBy(u => u, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var packet = new ChatPacket
        {
            Type = PacketType.UserList,
            Sender = "SUNUCU",
            Users = users
        };

        await BroadcastAsync(packet).ConfigureAwait(false);
    }

    private async Task BroadcastAsync(ChatPacket packet, string? excludeUsername = null)
    {
        foreach (var kvp in _clients)
        {
            if (excludeUsername != null && string.Equals(kvp.Key, excludeUsername, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            try
            {
                await kvp.Value.SendAsync(packet).ConfigureAwait(false);
            }
            catch
            {
                // Kopan istemci okuma döngüsünde temizlenir.
            }
        }
    }

    private void NotifyClientsUpdated()
    {
        var list = _clients.Values
            .Select(c => c.Info)
            .OrderBy(i => i.ConnectedAt)
            .ToList();
        ClientsUpdated?.Invoke(list);
    }

    private void Log(string text)
    {
        LogGenerated?.Invoke($"[{DateTime.Now:HH:mm:ss}] {text}");
    }

    public void Dispose()
    {
        _cts?.Cancel();
        try { _listener?.Stop(); } catch { }
        foreach (var kvp in _clients)
        {
            kvp.Value.Dispose();
        }
        _clients.Clear();
    }
}
