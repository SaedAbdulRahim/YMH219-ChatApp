using System.Text;

namespace ChatApp.Models;

/// <summary>
/// Sohbet veya sunucu günlüklerini yerel .txt dosyasına kaydeder.
/// </summary>
public static class ChatHistoryService
{
    public static void SaveToFile(string filePath, string headerTitle, IEnumerable<string> lines)
    {
        using var writer = new StreamWriter(filePath, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        writer.WriteLine($"=== {headerTitle} ===");
        writer.WriteLine($"Dışa Aktarma Zamanı: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
        writer.WriteLine(new string('-', 55));

        foreach (string line in lines)
        {
            writer.WriteLine(line);
        }
    }
}
