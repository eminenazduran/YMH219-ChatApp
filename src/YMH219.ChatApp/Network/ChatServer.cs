using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using YMH219.ChatApp.Models;

namespace YMH219.ChatApp.Network;

/// <summary>
/// Çoklu istemci, çoklu sohbet odası ve özel mesaj destekli asenkron TCP sohbet sunucusu.
/// </summary>
public sealed class ChatServer : IDisposable
{
    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private readonly ConcurrentDictionary<string, ClientSession> _sessions = new();
    private readonly ConcurrentDictionary<string, byte> _rooms = new(StringComparer.OrdinalIgnoreCase);
    private int _totalMessageCount;
    private bool _isRunning;
    private bool _disposed;

    public bool IsRunning => _isRunning;
    public int Port { get; private set; } = ChatProtocol.DefaultPort;
    public int TotalMessageCount => Volatile.Read(ref _totalMessageCount);

    public event Action<ServerLogEntry>? LogAdded;
    public event Action<IReadOnlyList<ClientInfo>>? ClientsChanged;
    public event Action<IReadOnlyList<string>>? RoomsChanged;
    public event Action<int>? MessageCountChanged;
    public event Action<bool>? ServerStateChanged;

    public ChatServer()
    {
        foreach (string room in ChatProtocol.DefaultRooms)
        {
            _rooms.TryAdd(room, 0);
        }
    }

    public IReadOnlyList<ClientInfo> GetConnectedClients()
    {
        return _sessions.Values
            .Select(s => s.Info)
            .OrderBy(c => c.ConnectedAt)
            .ToList();
    }

    public IReadOnlyList<string> GetRooms()
    {
        return _rooms.Keys.OrderBy(r => r, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>
    /// Belirtilen port üzerinde yerel ağa açık TCP dinleyicisini başlatır.
    /// </summary>
    public void Start(int port)
    {
        if (_isRunning)
            return;

        if (port < 1024 || port > 65535)
            throw new ArgumentOutOfRangeException(nameof(port), "Port numarası 1024 ile 65535 arasında olmalıdır.");

        try
        {
            Port = port;
            _cts = new CancellationTokenSource();
            _listener = new TcpListener(IPAddress.Any, port);
            _listener.Start();
            _isRunning = true;

            ServerStateChanged?.Invoke(true);
            RoomsChanged?.Invoke(GetRooms());
            AddLog(LogLevel.Info, "Sunucu", $"TCP sunucu başlatıldı (Yerel IP: {ChatProtocol.GetLocalIPv4Address()}:{port} | Localhost: 127.0.0.1:{port}).");

            _ = AcceptLoopAsync(_cts.Token);
        }
        catch (SocketException ex)
        {
            _isRunning = false;
            AddLog(LogLevel.Error, "Sunucu", $"Port {port} dinlenemedi: {ex.Message}");
            throw new InvalidOperationException($"Port {port} başlatılamadı. Port başka bir uygulama tarafından kullanılıyor olabilir.", ex);
        }
    }

    /// <summary>
    /// Tüm istemcileri bilgilendirerek sunucuyu güvenli biçimde durdurur.
    /// </summary>
    public async Task StopAsync()
    {
        if (!_isRunning)
            return;

        _isRunning = false;
        AddLog(LogLevel.Info, "Sunucu", "Sunucu durduruluyor...");

        try
        {
            _cts?.Cancel();
            _listener?.Stop();
        }
        catch
        {
            // Dinleyici kapanışındaki beklenen iptal hataları yoksayılır.
        }

        var disconnectPacket = ChatMessage.CreateDisconnect("Sunucu", "Sunucu yönetici tarafından kapatıldı.");
        var closeTasks = _sessions.Values.Select(async session =>
        {
            try
            {
                await session.SendAsync(disconnectPacket);
            }
            catch
            {
                // İstemci zaten kopmuş olabilir.
            }
            finally
            {
                session.Dispose();
            }
        });

        await Task.WhenAll(closeTasks);
        _sessions.Clear();

        ClientsChanged?.Invoke(Array.Empty<ClientInfo>());
        ServerStateChanged?.Invoke(false);
        AddLog(LogLevel.Info, "Sunucu", "Sunucu durduruldu.");
    }

    /// <summary>
    /// Belirli bir istemcinin bağlantısını sunucu tarafından sonlandırır.
    /// </summary>
    public async Task DisconnectClientAsync(string clientId, string reason = "Sunucu yöneticisi tarafından bağlantınız kesildi.")
    {
        if (_sessions.TryGetValue(clientId, out var session))
        {
            AddLog(LogLevel.Warning, "Sunucu", $"'{session.Info.Username}' istemcisinin bağlantısı kesiliyor.");
            try
            {
                await session.SendAsync(ChatMessage.CreateDisconnect("Sunucu", reason));
            }
            catch
            {
                // İstemci akışı kapalı olabilir.
            }
            finally
            {
                session.Dispose();
            }
        }
    }

    private async Task AcceptLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && _listener is not null)
        {
            try
            {
                TcpClient tcpClient = await _listener.AcceptTcpClientAsync(ct);
                _ = HandleClientAsync(tcpClient, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (SocketException ex) when (ct.IsCancellationRequested || !_isRunning)
            {
                _ = ex;
                break;
            }
            catch (Exception ex)
            {
                AddLog(LogLevel.Error, "Sunucu", $"İstemci kabul edilirken beklenmeyen hata: {ex.Message}");
            }
        }
    }

    private async Task HandleClientAsync(TcpClient tcpClient, CancellationToken serverCt)
    {
        ClientSession? session = null;
        var endPoint = tcpClient.Client.RemoteEndPoint as IPEndPoint;
        string ip = endPoint?.Address.ToString() ?? "Bilinmiyor";
        int port = endPoint?.Port ?? 0;

        try
        {
            using var stream = tcpClient.GetStream();
            using var reader = new StreamReader(stream, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: false, bufferSize: 4096, leaveOpen: true);
            using var writer = new StreamWriter(stream, new UTF8Encoding(false), bufferSize: 4096, leaveOpen: true) { AutoFlush = true };

            // İlk el sıkışma (Join) paketi için 10 saniye zaman aşımı uygula
            using var handshakeCts = CancellationTokenSource.CreateLinkedTokenSource(serverCt);
            handshakeCts.CancelAfter(TimeSpan.FromSeconds(10));

            string? firstLine = await reader.ReadLineAsync(handshakeCts.Token);
            ChatMessage? joinMsg = firstLine is not null ? ChatProtocol.Deserialize(firstLine) : null;

            if (joinMsg is null || joinMsg.Type != MessageType.Join)
            {
                await WriteRawAsync(writer, ChatMessage.CreateJoinReject("Geçersiz bağlantı isteği."));
                return;
            }

            var (isValidUser, userError) = ChatProtocol.ValidateUsername(joinMsg.Sender);
            if (!isValidUser)
            {
                await WriteRawAsync(writer, ChatMessage.CreateJoinReject(userError));
                AddLog(LogLevel.Warning, $"{ip}:{port}", $"Geçersiz kullanıcı adı reddedildi: {userError}");
                return;
            }

            string username = joinMsg.Sender.Trim();
            bool duplicate = _sessions.Values.Any(s => s.Info.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
            if (duplicate)
            {
                await WriteRawAsync(writer, ChatMessage.CreateJoinReject($"'{username}' kullanıcı adı zaten kullanımda. Lütfen farklı bir ad seçin."));
                AddLog(LogLevel.Warning, $"{ip}:{port}", $"Çakışan kullanıcı adı reddedildi: {username}");
                return;
            }

            var (validRoom, normalizedRoom, _) = ChatProtocol.ValidateRoomName(joinMsg.Room);
            string targetRoom = validRoom ? normalizedRoom : ChatProtocol.DefaultRoom;
            bool newRoomCreated = _rooms.TryAdd(targetRoom, 0);

            string clientId = Guid.NewGuid().ToString("N")[..8];
            var info = new ClientInfo(clientId, username, ip, port, targetRoom);
            session = new ClientSession(tcpClient, writer, info);
            _sessions[clientId] = session;

            AddLog(LogLevel.Connect, username, $"Bağlandı ({info.EndPointDisplay}) -> #{targetRoom}");
            ClientsChanged?.Invoke(GetConnectedClients());

            if (newRoomCreated)
            {
                RoomsChanged?.Invoke(GetRooms());
                await BroadcastRoomListAsync();
            }

            var roomUsers = GetRoomUsernames(targetRoom);
            var ack = ChatMessage.CreateJoinAck(
                targetRoom,
                GetRooms().ToList(),
                roomUsers,
                $"Sunucuya hoş geldin, {username}! Şu an #{targetRoom} odasındasın.");
            await session.SendAsync(ack);

            await BroadcastToRoomAsync(targetRoom, ChatMessage.CreateSystemNotice(targetRoom, $"{username} #{targetRoom} odasına katıldı."), excludeClientId: clientId);
            await BroadcastUserListToRoomAsync(targetRoom);

            // Ana mesaj okuma döngüsü
            while (!serverCt.IsCancellationRequested && tcpClient.Connected)
            {
                string? line = await reader.ReadLineAsync(serverCt);
                if (line is null)
                    break;

                if (line.Length > ChatProtocol.MaxPacketBytes)
                {
                    await session.SendAsync(ChatMessage.CreateError("Gönderilen paket izin verilen maksimum boyutu aştı."));
                    continue;
                }

                ChatMessage? packet = ChatProtocol.Deserialize(line);
                if (packet is null)
                {
                    await session.SendAsync(ChatMessage.CreateError("Geçersiz mesaj formatı alındı."));
                    continue;
                }

                if (packet.Type == MessageType.Disconnect)
                    break;

                await ProcessIncomingPacketAsync(session, packet);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal kapanış veya el sıkışma zaman aşımı
        }
        catch (IOException)
        {
            // İstemci bağlantıyı aniden kesti
        }
        catch (ObjectDisposedException)
        {
            // Oturum sonlandırıldı
        }
        catch (Exception ex)
        {
            AddLog(LogLevel.Error, session?.Info.Username ?? $"{ip}:{port}", $"Bağlantı hatası: {ex.Message}");
        }
        finally
        {
            if (session is not null && _sessions.TryRemove(session.Info.ClientId, out _))
            {
                string leftRoom = session.Info.CurrentRoom;
                string leftUser = session.Info.Username;

                AddLog(LogLevel.Disconnect, leftUser, $"Bağlantı kesildi ({session.Info.EndPointDisplay}).");
                ClientsChanged?.Invoke(GetConnectedClients());

                if (_isRunning)
                {
                    await BroadcastToRoomAsync(leftRoom, ChatMessage.CreateSystemNotice(leftRoom, $"{leftUser} sohbetten ayrıldı."));
                    await BroadcastUserListToRoomAsync(leftRoom);
                }

                session.Dispose();
            }
            else
            {
                tcpClient.Dispose();
            }
        }
    }

    private async Task ProcessIncomingPacketAsync(ClientSession session, ChatMessage packet)
    {
        switch (packet.Type)
        {
            case MessageType.RoomMessage:
            {
                var (isValid, err) = ChatProtocol.ValidateMessageContent(packet.Content);
                if (!isValid)
                {
                    await session.SendAsync(ChatMessage.CreateError(err));
                    return;
                }

                var outgoing = ChatMessage.CreateRoomMessage(session.Info.Username, session.Info.CurrentRoom, packet.Content.Trim());
                session.Info.MessageCount++;
                int total = Interlocked.Increment(ref _totalMessageCount);

                MessageCountChanged?.Invoke(total);
                ClientsChanged?.Invoke(GetConnectedClients());
                AddLog(LogLevel.Message, session.Info.Username, $"[#{session.Info.CurrentRoom}] {outgoing.Content}");

                await BroadcastToRoomAsync(session.Info.CurrentRoom, outgoing);
                break;
            }

            case MessageType.PrivateMessage:
            {
                var (isValid, err) = ChatProtocol.ValidateMessageContent(packet.Content);
                if (!isValid)
                {
                    await session.SendAsync(ChatMessage.CreateError(err));
                    return;
                }

                string targetName = (packet.Recipient ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(targetName))
                {
                    await session.SendAsync(ChatMessage.CreateError("Özel mesaj için hedef kullanıcı belirtilmelidir."));
                    return;
                }

                if (targetName.Equals(session.Info.Username, StringComparison.OrdinalIgnoreCase))
                {
                    await session.SendAsync(ChatMessage.CreateError("Kendinize özel mesaj gönderemezsiniz."));
                    return;
                }

                var targetSession = _sessions.Values.FirstOrDefault(s =>
                    s.Info.Username.Equals(targetName, StringComparison.OrdinalIgnoreCase));

                if (targetSession is null)
                {
                    await session.SendAsync(ChatMessage.CreateError($"'{targetName}' kullanıcısı şu anda çevrimiçi değil."));
                    return;
                }

                var dm = ChatMessage.CreatePrivateMessage(
                    session.Info.Username,
                    targetSession.Info.Username,
                    session.Info.CurrentRoom,
                    packet.Content.Trim());

                session.Info.MessageCount++;
                int total = Interlocked.Increment(ref _totalMessageCount);

                MessageCountChanged?.Invoke(total);
                ClientsChanged?.Invoke(GetConnectedClients());
                // Gizlilik gereği özel mesaj içeriği sunucu günlüğünde gösterilmez, yalnızca yönlendirme kaydedilir.
                AddLog(LogLevel.Message, session.Info.Username, $"[Özel Mesaj] {session.Info.Username} -> {targetSession.Info.Username} iletildi.");

                await targetSession.SendAsync(dm);
                await session.SendAsync(dm);
                break;
            }

            case MessageType.JoinRoom:
            {
                var (isValid, normalizedRoom, err) = ChatProtocol.ValidateRoomName(packet.Room);
                if (!isValid)
                {
                    await session.SendAsync(ChatMessage.CreateError(err));
                    return;
                }

                string oldRoom = session.Info.CurrentRoom;
                if (oldRoom.Equals(normalizedRoom, StringComparison.OrdinalIgnoreCase))
                    return;

                bool isNewRoom = _rooms.TryAdd(normalizedRoom, 0);
                session.Info.CurrentRoom = normalizedRoom;

                ClientsChanged?.Invoke(GetConnectedClients());
                AddLog(LogLevel.Info, session.Info.Username, $"Oda değiştirdi: #{oldRoom} -> #{normalizedRoom}");

                if (isNewRoom)
                {
                    RoomsChanged?.Invoke(GetRooms());
                    await BroadcastRoomListAsync();
                }

                await BroadcastToRoomAsync(oldRoom, ChatMessage.CreateSystemNotice(oldRoom, $"{session.Info.Username} #{oldRoom} odasından ayrıldı."));
                await BroadcastUserListToRoomAsync(oldRoom);

                await session.SendAsync(ChatMessage.CreateJoinAck(
                    normalizedRoom,
                    GetRooms().ToList(),
                    GetRoomUsernames(normalizedRoom),
                    $"#{normalizedRoom} odasına geçiş yapıldı."));

                await BroadcastToRoomAsync(normalizedRoom, ChatMessage.CreateSystemNotice(normalizedRoom, $"{session.Info.Username} #{normalizedRoom} odasına katıldı."), excludeClientId: session.Info.ClientId);
                await BroadcastUserListToRoomAsync(normalizedRoom);
                break;
            }
        }
    }

    private List<string> GetRoomUsernames(string room)
    {
        return _sessions.Values
            .Where(s => s.Info.CurrentRoom.Equals(room, StringComparison.OrdinalIgnoreCase))
            .Select(s => s.Info.Username)
            .OrderBy(u => u, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private async Task BroadcastToRoomAsync(string room, ChatMessage message, string? excludeClientId = null)
    {
        var targets = _sessions.Values
            .Where(s => s.Info.CurrentRoom.Equals(room, StringComparison.OrdinalIgnoreCase) &&
                        s.Info.ClientId != excludeClientId)
            .ToList();

        foreach (var target in targets)
        {
            try
            {
                await target.SendAsync(message);
            }
            catch
            {
                // Kopan istemci okuma döngüsünde temizlenir.
            }
        }
    }

    private async Task BroadcastUserListToRoomAsync(string room)
    {
        var users = GetRoomUsernames(room);
        await BroadcastToRoomAsync(room, ChatMessage.CreateUserList(room, users));
    }

    private async Task BroadcastRoomListAsync()
    {
        var packet = ChatMessage.CreateRoomList(GetRooms().ToList());
        foreach (var session in _sessions.Values)
        {
            try
            {
                await session.SendAsync(packet);
            }
            catch
            {
                // Kopan istemci okuma döngüsünde temizlenir.
            }
        }
    }

    private static async Task WriteRawAsync(StreamWriter writer, ChatMessage message)
    {
        await writer.WriteLineAsync(ChatProtocol.Serialize(message));
    }

    private void AddLog(LogLevel level, string source, string detail)
    {
        LogAdded?.Invoke(new ServerLogEntry(level, source, detail));
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _cts?.Cancel();
        _listener?.Stop();
        foreach (var session in _sessions.Values)
        {
            session.Dispose();
        }
        _sessions.Clear();
        _cts?.Dispose();
    }

    private sealed class ClientSession : IDisposable
    {
        private readonly TcpClient _tcpClient;
        private readonly StreamWriter _writer;
        private readonly SemaphoreSlim _writeLock = new(1, 1);
        private bool _disposed;

        public ClientInfo Info { get; }

        public ClientSession(TcpClient tcpClient, StreamWriter writer, ClientInfo info)
        {
            _tcpClient = tcpClient;
            _writer = writer;
            Info = info;
        }

        public async Task SendAsync(ChatMessage message)
        {
            if (_disposed)
                return;

            string serialized = ChatProtocol.Serialize(message);
            await _writeLock.WaitAsync();
            try
            {
                if (!_disposed && _tcpClient.Connected)
                {
                    await _writer.WriteLineAsync(serialized);
                }
            }
            finally
            {
                _writeLock.Release();
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            try { _tcpClient.Close(); } catch { }
            _tcpClient.Dispose();
            _writeLock.Dispose();
        }
    }
}
