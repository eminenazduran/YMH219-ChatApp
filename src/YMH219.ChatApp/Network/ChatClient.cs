using System.Net.Sockets;
using System.Text;
using YMH219.ChatApp.Models;

namespace YMH219.ChatApp.Network;

/// <summary>
/// TCP sunucusuna asenkron bağlanan, oda mesajlaşması ve özel mesaj gönderimini yöneten istemci sınıfı.
/// </summary>
public sealed class ChatClient : IDisposable
{
    private TcpClient? _tcpClient;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private CancellationTokenSource? _cts;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private bool _disposed;

    public bool IsConnected { get; private set; }
    public string Username { get; private set; } = string.Empty;
    public string CurrentRoom { get; private set; } = ChatProtocol.DefaultRoom;
    public string Host { get; private set; } = "127.0.0.1";
    public int Port { get; private set; } = ChatProtocol.DefaultPort;

    public event Action<ChatMessage>? MessageReceived;
    public event Action<IReadOnlyList<string>>? UsersUpdated;
    public event Action<IReadOnlyList<string>>? RoomsUpdated;
    public event Action<string>? RoomChanged;
    public event Action<bool, string>? ConnectionStateChanged;
    public event Action<string>? ErrorOccurred;

    /// <summary>
    /// Sunucuya TCP üzerinden bağlanır ve kullanıcı adı doğrulamasını tamamlar.
    /// </summary>
    public async Task ConnectAsync(string host, int port, string username, string initialRoom = ChatProtocol.DefaultRoom)
    {
        if (IsConnected)
            return;

        if (string.IsNullOrWhiteSpace(host))
            throw new ArgumentException("Sunucu IP adresi veya ana bilgisayar adı boş olamaz.", nameof(host));

        if (port < 1024 || port > 65535)
            throw new ArgumentOutOfRangeException(nameof(port), "Port numarası 1024 ile 65535 arasında olmalıdır.");

        var (isValidUser, userError) = ChatProtocol.ValidateUsername(username);
        if (!isValidUser)
            throw new ArgumentException(userError, nameof(username));

        Host = host.Trim();
        Port = port;
        Username = username.Trim();
        CurrentRoom = string.IsNullOrWhiteSpace(initialRoom) ? ChatProtocol.DefaultRoom : initialRoom.Trim();

        var tcpClient = new TcpClient();
        try
        {
            using var connectCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await tcpClient.ConnectAsync(Host, Port, connectCts.Token);

            var stream = tcpClient.GetStream();
            var reader = new StreamReader(stream, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: false, bufferSize: 4096, leaveOpen: true);
            var writer = new StreamWriter(stream, new UTF8Encoding(false), bufferSize: 4096, leaveOpen: true) { AutoFlush = true };

            // Join isteği gönder ve sunucu yanıtını bekle
            await writer.WriteLineAsync(ChatProtocol.Serialize(ChatMessage.CreateJoin(Username, CurrentRoom)));

            using var ackCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            string? responseLine = await reader.ReadLineAsync(ackCts.Token);
            ChatMessage? response = responseLine is not null ? ChatProtocol.Deserialize(responseLine) : null;

            if (response is null)
                throw new InvalidOperationException("Sunucudan geçerli bir karşılama yanıtı alınamadı.");

            if (response.Type == MessageType.JoinReject)
                throw new InvalidOperationException(string.IsNullOrWhiteSpace(response.Content) ? "Bağlantı sunucu tarafından reddedildi." : response.Content);

            if (response.Type != MessageType.JoinAck)
                throw new InvalidOperationException("Sunucudan beklenmeyen protokol yanıtı alındı.");

            _tcpClient = tcpClient;
            _reader = reader;
            _writer = writer;
            _cts = new CancellationTokenSource();
            IsConnected = true;
            CurrentRoom = response.Room;

            ConnectionStateChanged?.Invoke(true, $"{Host}:{Port} sunucusuna bağlandı");
            RoomChanged?.Invoke(CurrentRoom);

            if (response.Rooms is not null)
                RoomsUpdated?.Invoke(response.Rooms);

            if (response.Users is not null)
                UsersUpdated?.Invoke(response.Users);

            if (!string.IsNullOrWhiteSpace(response.Content))
                MessageReceived?.Invoke(ChatMessage.CreateSystemNotice(CurrentRoom, response.Content));

            _ = ReceiveLoopAsync(_cts.Token);
        }
        catch (OperationCanceledException)
        {
            tcpClient.Dispose();
            throw new TimeoutException($"Sunucuya ({Host}:{Port}) bağlanırken zaman aşımı oluştu. Sunucunun açık olduğundan emin olun.");
        }
        catch (SocketException ex)
        {
            tcpClient.Dispose();
            throw new InvalidOperationException($"Sunucuya ({Host}:{Port}) ulaşılamadı: {ex.Message}", ex);
        }
        catch
        {
            tcpClient.Dispose();
            throw;
        }
    }

    public async Task SendRoomMessageAsync(string content)
    {
        EnsureConnected();
        var (isValid, err) = ChatProtocol.ValidateMessageContent(content);
        if (!isValid)
        {
            ErrorOccurred?.Invoke(err);
            return;
        }

        await SendPacketAsync(ChatMessage.CreateRoomMessage(Username, CurrentRoom, content.Trim()));
    }

    public async Task SendPrivateMessageAsync(string recipient, string content)
    {
        EnsureConnected();
        if (string.IsNullOrWhiteSpace(recipient))
        {
            ErrorOccurred?.Invoke("Özel mesaj için hedef kullanıcı seçilmelidir.");
            return;
        }

        var (isValid, err) = ChatProtocol.ValidateMessageContent(content);
        if (!isValid)
        {
            ErrorOccurred?.Invoke(err);
            return;
        }

        await SendPacketAsync(ChatMessage.CreatePrivateMessage(Username, recipient.Trim(), CurrentRoom, content.Trim()));
    }

    public async Task JoinRoomAsync(string roomName)
    {
        EnsureConnected();
        var (isValid, normalized, err) = ChatProtocol.ValidateRoomName(roomName);
        if (!isValid)
        {
            ErrorOccurred?.Invoke(err);
            return;
        }

        await SendPacketAsync(ChatMessage.CreateJoinRoom(Username, normalized));
    }

    public async Task DisconnectAsync(string reason = "Kullanıcı bağlantıyı kesti.")
    {
        if (!IsConnected)
            return;

        try
        {
            await SendPacketAsync(ChatMessage.CreateDisconnect(Username, reason));
        }
        catch
        {
            // Bağlantı zaten kopmuş olabilir.
        }

        CleanupConnection(reason);
    }

    private async Task ReceiveLoopAsync(CancellationToken ct)
    {
        string disconnectReason = "Sunucu bağlantısı sona erdi.";
        try
        {
            while (!ct.IsCancellationRequested && _reader is not null)
            {
                string? line = await _reader.ReadLineAsync(ct);
                if (line is null)
                    break;

                ChatMessage? packet = ChatProtocol.Deserialize(line);
                if (packet is null)
                    continue;

                switch (packet.Type)
                {
                    case MessageType.RoomMessage:
                    case MessageType.PrivateMessage:
                        packet.IsOwnMessage = packet.Sender.Equals(Username, StringComparison.OrdinalIgnoreCase);
                        MessageReceived?.Invoke(packet);
                        break;

                    case MessageType.SystemNotice:
                        MessageReceived?.Invoke(packet);
                        break;

                    case MessageType.UserList:
                        if (packet.Users is not null)
                            UsersUpdated?.Invoke(packet.Users);
                        break;

                    case MessageType.RoomList:
                        if (packet.Rooms is not null)
                            RoomsUpdated?.Invoke(packet.Rooms);
                        break;

                    case MessageType.JoinAck:
                        CurrentRoom = packet.Room;
                        RoomChanged?.Invoke(CurrentRoom);
                        if (packet.Rooms is not null)
                            RoomsUpdated?.Invoke(packet.Rooms);
                        if (packet.Users is not null)
                            UsersUpdated?.Invoke(packet.Users);
                        if (!string.IsNullOrWhiteSpace(packet.Content))
                            MessageReceived?.Invoke(ChatMessage.CreateSystemNotice(CurrentRoom, packet.Content));
                        break;

                    case MessageType.Error:
                        ErrorOccurred?.Invoke(packet.Content);
                        MessageReceived?.Invoke(packet);
                        break;

                    case MessageType.Disconnect:
                        disconnectReason = string.IsNullOrWhiteSpace(packet.Content) ? "Sunucu bağlantıyı kapattı." : packet.Content;
                        return;
                }
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (IOException)
        {
            disconnectReason = "Ağ bağlantısı kesildi.";
        }
        catch (ObjectDisposedException)
        {
            return;
        }
        catch (Exception ex)
        {
            disconnectReason = $"Bağlantı hatası: {ex.Message}";
            ErrorOccurred?.Invoke(disconnectReason);
        }
        finally
        {
            if (IsConnected)
            {
                CleanupConnection(disconnectReason);
            }
        }
    }

    private async Task SendPacketAsync(ChatMessage message)
    {
        if (!IsConnected || _writer is null)
            throw new InvalidOperationException("Sunucuya bağlı değilsiniz.");

        string json = ChatProtocol.Serialize(message);
        await _writeLock.WaitAsync();
        try
        {
            if (IsConnected && _writer is not null)
            {
                await _writer.WriteLineAsync(json);
            }
        }
        catch (Exception ex)
        {
            CleanupConnection($"Mesaj gönderilirken bağlantı koptu: {ex.Message}");
            throw new InvalidOperationException("Mesaj gönderilemedi; sunucu bağlantısı kesildi.", ex);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private void EnsureConnected()
    {
        if (!IsConnected)
            throw new InvalidOperationException("Bu işlem için önce sunucuya bağlanmalısınız.");
    }

    private void CleanupConnection(string reason)
    {
        if (!IsConnected)
            return;

        IsConnected = false;

        try { _cts?.Cancel(); } catch { }
        try { _reader?.Dispose(); } catch { }
        try { _writer?.Dispose(); } catch { }
        try { _tcpClient?.Close(); } catch { }
        try { _tcpClient?.Dispose(); } catch { }

        _reader = null;
        _writer = null;
        _tcpClient = null;
        _cts?.Dispose();
        _cts = null;

        UsersUpdated?.Invoke(Array.Empty<string>());
        ConnectionStateChanged?.Invoke(false, reason);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        CleanupConnection("Uygulama kapatıldı.");
        _writeLock.Dispose();
    }
}
