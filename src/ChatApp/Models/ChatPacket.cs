using System.Text.Json;

namespace ChatApp.Models;

/// <summary>
/// TCP akışı üzerinden satır bazlı JSON olarak iletilen veri paketi.
/// </summary>
public class ChatPacket
{
    public PacketType Type { get; set; }
    public string Sender { get; set; } = string.Empty;
    public string? Recipient { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public List<string>? Users { get; set; }

    public string FormattedTime => Timestamp.ToString("HH:mm:ss");

    public string ToJsonLine() => JsonSerializer.Serialize(this);

    public static ChatPacket? FromJsonLine(string? line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<ChatPacket>(line);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
