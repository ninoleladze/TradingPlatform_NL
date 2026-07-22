namespace TradingPlatform.Models;

public class PendingOrder
{
    public Guid      Id           { get; init; } = Guid.NewGuid();
    public string    AssetId      { get; init; } = string.Empty;
    public string    AssetSymbol  { get; init; } = string.Empty;
    public OrderType Type         { get; init; }
    public decimal   TriggerPrice { get; init; }
    public decimal   Quantity     { get; init; }
    public DateTime  CreatedAt    { get; init; } = DateTime.UtcNow;
}
