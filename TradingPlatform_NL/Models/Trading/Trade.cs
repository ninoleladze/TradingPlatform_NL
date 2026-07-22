namespace TradingPlatform.Models;


public class Trade
{
    public Guid        Id          { get; init; } = Guid.NewGuid();
    public Guid        UserId      { get; init; }
    public string      UserEmail   { get; init; } = string.Empty;
    public Guid        AssetId     { get; init; }
    public string      AssetSymbol { get; init; } = string.Empty;
    public string      AssetName   { get; init; } = string.Empty;
    public AssetType   AssetType   { get; init; }
    public TradeType   TradeType   { get; init; }
    public TradeStatus Status      { get; init; } = TradeStatus.Executed;
    public decimal     Quantity    { get; init; }
    public decimal     PricePerUnit { get; init; }
    public decimal     TotalAmount  { get; init; }
    public decimal     Fee          { get; init; }
    public decimal     NetAmount    { get; init; }
    public DateTime    ExecutedAt   { get; init; } = DateTime.UtcNow;
    public string      Notes        { get; init; } = string.Empty;
}
