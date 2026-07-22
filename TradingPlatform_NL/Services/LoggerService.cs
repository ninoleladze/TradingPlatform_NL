using TradingPlatform.Models;

namespace TradingPlatform.Services;

public static class LoggerService
{
    private static readonly string LogFilePath = Path.Combine("Data", "logs.txt");
    private static readonly object _lock = new();

    public static void Log(LogLevel level, string message)
    {
        var entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level.ToString().ToUpper()}] {message}";
        lock (_lock)
        {
            try
            {
                Directory.CreateDirectory("Data");
                File.AppendAllText(LogFilePath, entry + Environment.NewLine);
            }
            catch { }
        }
    }

    public static void Info(string message) => Log(LogLevel.Info, message);
    public static void Warning(string message) => Log(LogLevel.Warning, message);
    public static void Error(string message) => Log(LogLevel.Error, message);
}
