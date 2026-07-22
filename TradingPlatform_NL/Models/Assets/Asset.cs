using System.Text.Json.Serialization;

namespace TradingPlatform.Models;

public abstract class Asset
{
    private decimal  _currentPrice;
    private decimal  _previousPrice;
    private DateTime _lastUpdated = DateTime.UtcNow;
    private bool     _isActive    = true;

    public Guid      Id          { get; init; } = Guid.NewGuid();
    public string    Symbol      { get; init; } = string.Empty;
    public string    Name        { get; init; } = string.Empty;
    public AssetType AssetType   { get; init; }
    public string    Description { get; init; } = string.Empty;

    [JsonInclude] public decimal  CurrentPrice  { get => _currentPrice;  init => _currentPrice  = value; }
    [JsonInclude] public decimal  PreviousPrice { get => _previousPrice; init => _previousPrice = value; }
    [JsonInclude] public bool     IsActive      { get => _isActive;      init => _isActive      = value; }
    [JsonInclude] public DateTime LastUpdated   { get => _lastUpdated;   private set => _lastUpdated   = value; }

    public decimal PriceChange        => _currentPrice - _previousPrice;
    public decimal PriceChangePercent => _previousPrice == 0 ? 0
        : (PriceChange / _previousPrice) * 100m;

    public void UpdatePrice(decimal newPrice)
    {
        _previousPrice = _currentPrice;
        _currentPrice  = Math.Max(0.01m, newPrice);
        _lastUpdated   = DateTime.UtcNow;
    }

    public void ApplyPriceChangePct(decimal changePct) =>
        UpdatePrice(_currentPrice * (1m + changePct));

    public void Deactivate() => _isActive = false;

    public virtual string GetDisplayInfo() =>
        $"{Symbol,-6} | {Name,-20} | ${_currentPrice,10:F2} | {PriceChangePercent:+0.00;-0.00}%";

    public virtual string GetDetailedInfo() => ToString();

    public override string ToString() =>
        $"[{AssetType}] {Symbol} - {Name} @ ${_currentPrice:F2}";
}
