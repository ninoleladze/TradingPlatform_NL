namespace TradingPlatform.Models;

public class TransactionLog
{
    public Guid     Id          { get; init; } = Guid.NewGuid();
    public DateTime Timestamp   { get; init; } = DateTime.UtcNow;
    public LogLevel Level       { get; init; }
    public string   UserEmail   { get; init; } = string.Empty;
    public string   Action      { get; init; } = string.Empty;
    public string   Description { get; init; } = string.Empty;
    public decimal? Amount      { get; init; }
    public bool     Success     { get; init; }

    public override string ToString() =>
        $"[{Timestamp:yyyy-MM-dd HH:mm:ss}] [{Level.ToString().ToUpper(),-7}] {Description}";
}
