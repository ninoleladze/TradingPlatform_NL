using System.Text.Json.Serialization;

namespace TradingPlatform.Models;

public class UserAsset
{
    private decimal  _quantity;
    private decimal  _averageBuyPrice;
    private DateTime _lastUpdated = DateTime.UtcNow;

    public Guid      Id             { get; init; } = Guid.NewGuid();
    public Guid      UserId         { get; init; }
    public Guid      AssetId        { get; init; }
    public string    AssetSymbol    { get; init; } = string.Empty;
    public string    AssetName      { get; init; } = string.Empty;
    public AssetType AssetType      { get; init; }
    public DateTime  FirstPurchased { get; init; } = DateTime.UtcNow;

    [JsonInclude] public decimal  Quantity        { get => _quantity;        init => _quantity        = value; }
    [JsonInclude] public decimal  AverageBuyPrice { get => _averageBuyPrice; init => _averageBuyPrice = value; }
    [JsonInclude] public DateTime LastUpdated     { get => _lastUpdated;     private set => _lastUpdated     = value; }

    public void MergeWith(decimal additionalQty, decimal purchasePrice)
    {
        if (additionalQty <= 0) return;
        var totalCost    = (_averageBuyPrice * _quantity) + (purchasePrice * additionalQty);
        _quantity       += additionalQty;
        _averageBuyPrice = totalCost / _quantity;
        _lastUpdated     = DateTime.UtcNow;
    }

    public void Reduce(decimal quantity)
    {
        _quantity    -= quantity;
        _lastUpdated  = DateTime.UtcNow;
    }

    public decimal GetCurrentValue(decimal currentPrice)        => _quantity * currentPrice;
    public decimal GetCostBasis()                               => _quantity * _averageBuyPrice;
    public decimal GetProfitLoss(decimal currentPrice)          => GetCurrentValue(currentPrice) - GetCostBasis();
    public decimal GetProfitLossPercent(decimal currentPrice)   =>
        _averageBuyPrice == 0 ? 0 : ((currentPrice - _averageBuyPrice) / _averageBuyPrice) * 100m;
}
