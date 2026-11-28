namespace YMH219.ChatApp.Models;

/// <summary>
/// Sunucuya bağlı bir istemcinin temel bağlantı ve oturum bilgilerini tutar.
/// </summary>
public sealed class ClientInfo
{
    public string ClientId { get; }
    public string Username { get; set; }
    public string IpAddress { get; }
    public int Port { get; }
    public string CurrentRoom { get; set; }
    public DateTime ConnectedAt { get; }
    public int MessageCount { get; set; }

    public string EndPointDisplay => $"{IpAddress}:{Port}";
    public string ConnectedAtDisplay => ConnectedAt.ToString("HH:mm:ss");

    public ClientInfo(string clientId, string username, string ipAddress, int port, string initialRoom)
    {
        ClientId = clientId;
        Username = username;
        IpAddress = ipAddress;
        Port = port;
        CurrentRoom = initialRoom;
        ConnectedAt = DateTime.Now;
    }
}
