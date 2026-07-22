using System.Text.Json.Serialization;

namespace TradingPlatform.Models;

public class ShortPosition
{
    private decimal  _quantity;
    private decimal  _margin;
    private DateTime _lastUpdated = DateTime.UtcNow;

    public Guid     Id          { get; init; } = Guid.NewGuid();
    public Guid     AssetId     { get; init; }
    public string   AssetSymbol { get; init; } = string.Empty;
    public string   AssetName   { get; init; } = string.Empty;
    public decimal  EntryPrice  { get; init; }
    public DateTime OpenedAt    { get; init; } = DateTime.UtcNow;

    [JsonInclude] public decimal  Quantity    { get => _quantity;    init => _quantity    = value; }
    [JsonInclude] public decimal  Margin      { get => _margin;      init => _margin      = value; }
    [JsonInclude] public DateTime LastUpdated { get => _lastUpdated; private set => _lastUpdated = value; }

    public void Reduce(decimal quantity, decimal marginReleased)
    {
        _quantity   -= quantity;
        _margin     -= marginReleased;
        _lastUpdated = DateTime.UtcNow;
    }

    public decimal GetUnrealizedPnl(decimal currentPrice) => (EntryPrice - currentPrice) * _quantity;
}
