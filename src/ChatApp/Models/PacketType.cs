namespace ChatApp.Models;

/// <summary>
/// İstemci ve sunucu arasında gönderilen mesaj paketlerinin türleri.
/// </summary>
public enum PacketType
{
    Join,
    JoinAccepted,
    JoinRejected,
    BroadcastMessage,
    DirectMessage,
    SystemNotice,
    UserList,
    Disconnect
}
