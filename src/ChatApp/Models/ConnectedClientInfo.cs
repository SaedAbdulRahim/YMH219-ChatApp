namespace ChatApp.Models;

/// <summary>
/// Sunucuya bağlı bir istemcinin arayüzde listelenecek temel bilgilerini tutar.
/// </summary>
public class ConnectedClientInfo
{
    public string Username { get; init; } = string.Empty;
    public string EndPoint { get; init; } = string.Empty;
    public DateTime ConnectedAt { get; init; } = DateTime.Now;

    public string ConnectedAtFormatted => ConnectedAt.ToString("HH:mm:ss");
}
