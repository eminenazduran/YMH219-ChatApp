using System.Text;
using YMH219.ChatApp.Models;

namespace YMH219.ChatApp.Services;

/// <summary>
/// Sohbet geçmişini ve sunucu olay günlüklerini UTF-8 .txt dosyasına kaydeder.
/// </summary>
public static class ChatHistoryExporter
{
    public static async Task ExportChatHistoryAsync(
        string filePath,
        string username,
        string roomName,
        IEnumerable<ChatMessage> messages)
    {
        var sb = new StringBuilder();
        sb.AppendLine("============================================================");
        sb.AppendLine("  YMH219 ChatApp — Sohbet Geçmişi Kaydı");
        sb.AppendLine($"  Kullanıcı : {username}");
        sb.AppendLine($"  Oda       : #{roomName}");
        sb.AppendLine($"  Tarih     : {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine("============================================================");
        sb.AppendLine();

        int count = 0;
        foreach (var message in messages)
        {
            sb.AppendLine(message.FormatForExport());
            count++;
        }

        sb.AppendLine();
        sb.AppendLine($"--- Toplam {count} kayıt dışa aktarıldı ---");

        await File.WriteAllTextAsync(filePath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    public static async Task ExportServerLogsAsync(string filePath, IEnumerable<ServerLogEntry> logs)
    {
        var sb = new StringBuilder();
        sb.AppendLine("============================================================");
        sb.AppendLine("  YMH219 ChatApp — Sunucu Olay Günlüğü");
        sb.AppendLine($"  Tarih     : {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine("============================================================");
        sb.AppendLine();

        int count = 0;
        foreach (var entry in logs)
        {
            sb.AppendLine(entry.FormatLine());
            count++;
        }

        sb.AppendLine();
        sb.AppendLine($"--- Toplam {count} günlük satırı dışa aktarıldı ---");

        await File.WriteAllTextAsync(filePath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }
}
