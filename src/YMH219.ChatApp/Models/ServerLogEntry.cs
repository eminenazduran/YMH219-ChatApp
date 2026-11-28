namespace YMH219.ChatApp.Models;

/// <summary>
/// Sunucu panelinde gösterilen ve dosyaya kaydedilebilen zaman damgalı olay kaydı.
/// </summary>
public sealed class ServerLogEntry
{
    public DateTime Timestamp { get; }
    public LogLevel Level { get; }
    public string Source { get; }
    public string Message { get; }

    public ServerLogEntry(LogLevel level, string source, string message)
    {
        Timestamp = DateTime.Now;
        Level = level;
        Source = source;
        Message = message;
    }

    public string FormatLine()
    {
        string levelTag = Level.ToString().ToUpperInvariant().PadRight(10);
        return $"[{Timestamp:yyyy-MM-dd HH:mm:ss}] [{levelTag}] [{Source}] {Message}";
    }
}
