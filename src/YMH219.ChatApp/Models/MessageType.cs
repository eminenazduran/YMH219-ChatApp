namespace YMH219.ChatApp.Models;

/// <summary>
/// İstemci ve sunucu arasındaki TCP protokol mesaj türlerini tanımlar.
/// </summary>
public enum MessageType
{
    Join,
    JoinAck,
    JoinReject,
    RoomMessage,
    PrivateMessage,
    JoinRoom,
    RoomList,
    UserList,
    SystemNotice,
    Disconnect,
    Error
}

/// <summary>
/// Sunucu olay günlükleri için önem derecesi seviyeleri.
/// </summary>
public enum LogLevel
{
    Info,
    Connect,
    Disconnect,
    Message,
    Warning,
    Error
}
