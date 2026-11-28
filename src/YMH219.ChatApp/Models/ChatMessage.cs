using System.Text.Json.Serialization;

namespace YMH219.ChatApp.Models;

/// <summary>
/// TCP ağı üzerinden iletilen ve arayüzde görüntülenen mesaj paketini temsil eder.
/// </summary>
public sealed class ChatMessage
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public MessageType Type { get; set; }
    public string Sender { get; set; } = string.Empty;
    public string? Recipient { get; set; }
    public string Room { get; set; } = "Genel";
    public string Content { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public List<string>? Users { get; set; }
    public List<string>? Rooms { get; set; }

    [JsonIgnore]
    public bool IsOwnMessage { get; set; }

    public string TimeDisplay => Timestamp.ToString("HH:mm:ss");

    public static ChatMessage CreateJoin(string username, string room) => new()
    {
        Type = MessageType.Join,
        Sender = username,
        Room = room,
        Timestamp = DateTime.Now
    };

    public static ChatMessage CreateJoinAck(string room, List<string> rooms, List<string> users, string welcomeText) => new()
    {
        Type = MessageType.JoinAck,
        Sender = "Sunucu",
        Room = room,
        Rooms = rooms,
        Users = users,
        Content = welcomeText,
        Timestamp = DateTime.Now
    };

    public static ChatMessage CreateJoinReject(string reason) => new()
    {
        Type = MessageType.JoinReject,
        Sender = "Sunucu",
        Content = reason,
        Timestamp = DateTime.Now
    };

    public static ChatMessage CreateRoomMessage(string sender, string room, string content) => new()
    {
        Type = MessageType.RoomMessage,
        Sender = sender,
        Room = room,
        Content = content,
        Timestamp = DateTime.Now
    };

    public static ChatMessage CreatePrivateMessage(string sender, string recipient, string room, string content) => new()
    {
        Type = MessageType.PrivateMessage,
        Sender = sender,
        Recipient = recipient,
        Room = room,
        Content = content,
        Timestamp = DateTime.Now
    };

    public static ChatMessage CreateJoinRoom(string sender, string targetRoom) => new()
    {
        Type = MessageType.JoinRoom,
        Sender = sender,
        Room = targetRoom,
        Timestamp = DateTime.Now
    };

    public static ChatMessage CreateSystemNotice(string room, string content) => new()
    {
        Type = MessageType.SystemNotice,
        Sender = "Sistem",
        Room = room,
        Content = content,
        Timestamp = DateTime.Now
    };

    public static ChatMessage CreateUserList(string room, List<string> users) => new()
    {
        Type = MessageType.UserList,
        Sender = "Sunucu",
        Room = room,
        Users = users,
        Timestamp = DateTime.Now
    };

    public static ChatMessage CreateRoomList(List<string> rooms) => new()
    {
        Type = MessageType.RoomList,
        Sender = "Sunucu",
        Rooms = rooms,
        Timestamp = DateTime.Now
    };

    public static ChatMessage CreateDisconnect(string sender, string reason) => new()
    {
        Type = MessageType.Disconnect,
        Sender = sender,
        Content = reason,
        Timestamp = DateTime.Now
    };

    public static ChatMessage CreateError(string content) => new()
    {
        Type = MessageType.Error,
        Sender = "Sunucu",
        Content = content,
        Timestamp = DateTime.Now
    };

    /// <summary>
    /// Mesajı .txt dışa aktarımı için okunabilir tek satır formatına dönüştürür.
    /// </summary>
    public string FormatForExport()
    {
        string time = Timestamp.ToString("yyyy-MM-dd HH:mm:ss");
        return Type switch
        {
            MessageType.PrivateMessage => $"[{time}] [ÖZEL | {Sender} -> {Recipient}] {Content}",
            MessageType.SystemNotice => $"[{time}] [SİSTEM | #{Room}] {Content}",
            MessageType.Error => $"[{time}] [HATA] {Content}",
            _ => $"[{time}] [#{Room}] {Sender}: {Content}"
        };
    }
}
