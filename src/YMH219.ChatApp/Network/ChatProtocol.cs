using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using YMH219.ChatApp.Models;

namespace YMH219.ChatApp.Network;

/// <summary>
/// Satır sonlu (NDJSON) TCP mesajlaşma protokolü, doğrulama kuralları ve yerel ağ yardımcılarını içerir.
/// </summary>
public static partial class ChatProtocol
{
    public const int DefaultPort = 5050;
    public const int MaxMessageLength = 2000;
    public const int MaxPacketBytes = 32 * 1024;
    public const int MinUsernameLength = 2;
    public const int MaxUsernameLength = 24;
    public const string DefaultRoom = "Genel";

    public static readonly string[] DefaultRooms = ["Genel", "Yazılım", "Proje"];

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    [GeneratedRegex(@"^[\p{L}\p{N}_\-\.]{2,24}$")]
    private static partial Regex UsernameRegex();

    [GeneratedRegex(@"^[\p{L}\p{N}_\-\s]{2,24}$")]
    private static partial Regex RoomNameRegex();

    public static string Serialize(ChatMessage message)
    {
        return JsonSerializer.Serialize(message, SerializerOptions);
    }

    public static ChatMessage? Deserialize(string jsonLine)
    {
        if (string.IsNullOrWhiteSpace(jsonLine) || jsonLine.Length > MaxPacketBytes)
            return null;

        try
        {
            return JsonSerializer.Deserialize<ChatMessage>(jsonLine, SerializerOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static (bool IsValid, string ErrorMessage) ValidateUsername(string? username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return (false, "Kullanıcı adı boş bırakılamaz.");

        string trimmed = username.Trim();
        if (trimmed.Length < MinUsernameLength || trimmed.Length > MaxUsernameLength)
            return (false, $"Kullanıcı adı {MinUsernameLength} ile {MaxUsernameLength} karakter arasında olmalıdır.");

        if (!UsernameRegex().IsMatch(trimmed))
            return (false, "Kullanıcı adı yalnızca harf, rakam, alt çizgi (_), tire (-) veya nokta (.) içerebilir.");

        if (trimmed.Equals("Sunucu", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("Sistem", StringComparison.OrdinalIgnoreCase))
            return (false, "Bu kullanıcı adı sistem tarafından ayrılmıştır.");

        return (true, string.Empty);
    }

    public static (bool IsValid, string NormalizedRoom, string ErrorMessage) ValidateRoomName(string? roomName)
    {
        if (string.IsNullOrWhiteSpace(roomName))
            return (false, string.Empty, "Oda adı boş olamaz.");

        string cleaned = roomName.Trim().TrimStart('#').Trim();
        if (!RoomNameRegex().IsMatch(cleaned))
            return (false, string.Empty, "Oda adı 2-24 karakter olmalı ve yalnızca harf, rakam veya tire içermelidir.");

        return (true, cleaned, string.Empty);
    }

    public static (bool IsValid, string ErrorMessage) ValidateMessageContent(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return (false, "Boş mesaj gönderilemez.");

        if (content.Length > MaxMessageLength)
            return (false, $"Mesaj en fazla {MaxMessageLength} karakter olabilir.");

        return (true, string.Empty);
    }

    /// <summary>
    /// Makinenin yerel ağ (LAN) üzerindeki IPv4 adresini döndürür; bulunamazsa 127.0.0.1 döner.
    /// </summary>
    public static string GetLocalIPv4Address()
    {
        try
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
                    return ip.ToString();
            }
        }
        catch
        {
            // Yerel ağ adresi alınamazsa loopback adresine geri dönülür.
        }

        return IPAddress.Loopback.ToString();
    }
}
