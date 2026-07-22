using System.Text.Json.Serialization;
using TradingPlatform.Services;

namespace TradingPlatform.Models;

public class Portfolio
{
    private decimal             _cashBalance;
    private List<UserAsset>     _holdings       = [];
    private List<ShortPosition> _shortPositions = [];
    private DateTime            _lastUpdated    = DateTime.UtcNow;

    public Guid     Id        { get; init; } = Guid.NewGuid();
    public Guid     UserId    { get; init; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

    [JsonInclude] public decimal  CashBalance { get => _cashBalance; init => _cashBalance = value; }
    [JsonInclude] public DateTime LastUpdated { get => _lastUpdated; private set => _lastUpdated = value; }

    [JsonIgnore]
    public IReadOnlyList<UserAsset> Holdings => _holdings;

    [JsonInclude, JsonPropertyName("Holdings")]
    private List<UserAsset> HoldingsData { get => _holdings; set => _holdings = value ?? []; }

    [JsonIgnore]
    public IReadOnlyList<ShortPosition> ShortPositions => _shortPositions;

    [JsonInclude, JsonPropertyName("ShortPositions")]
    private List<ShortPosition> ShortPositionsData { get => _shortPositions; set => _shortPositions = value ?? []; }

    public void Credit(decimal amount)
    {
        _cashBalance += amount;
        _lastUpdated  = DateTime.UtcNow;
    }

    public bool Debit(decimal amount)
    {
        if (_cashBalance < amount) return false;
        _cashBalance -= amount;
        _lastUpdated  = DateTime.UtcNow;
        return true;
    }

    public void AddOrUpdateHolding(Guid userId, Asset asset, decimal quantity, decimal price)
    {
        var existing = FindHolding(asset.Id);
        if (existing != null)
            existing.MergeWith(quantity, price);
        else
            _holdings.Add(new UserAsset
            {
                UserId         = userId,
                AssetId        = asset.Id,
                AssetSymbol    = asset.Symbol,
                AssetName      = asset.Name,
                AssetType      = asset.AssetType,
                Quantity       = quantity,
                AverageBuyPrice = price
            });
        _lastUpdated = DateTime.UtcNow;
    }

    public bool ReduceHolding(Guid assetId, decimal quantity)
    {
        if (quantity <= 0) return false;
        var holding = FindHolding(assetId);
        if (holding == null || holding.Quantity < quantity) return false;
        holding.Reduce(quantity);
        if (holding.Quantity == 0) _holdings.Remove(holding);
        _lastUpdated = DateTime.UtcNow;
        return true;
    }

    public UserAsset? FindHolding(Guid assetId) =>
        _holdings.FirstOrDefault(h => h.AssetId == assetId);

    public bool OpenShort(Guid assetId, string symbol, string name, decimal quantity, decimal entryPrice, decimal margin)
    {
        if (quantity <= 0 || FindShortPosition(assetId) != null) return false;
        _shortPositions.Add(new ShortPosition
        {
            AssetId     = assetId,
            AssetSymbol = symbol,
            AssetName   = name,
            Quantity    = quantity,
            EntryPrice  = entryPrice,
            Margin      = margin
        });
        _lastUpdated = DateTime.UtcNow;
        return true;
    }

    public ShortCoverResult? CloseShort(Guid assetId, decimal quantity)
    {
        if (quantity <= 0) return null;
        var pos = FindShortPosition(assetId);
        if (pos == null || pos.Quantity < quantity) return null;

        var marginReleased = pos.Margin * (quantity / pos.Quantity);
        var result = new ShortCoverResult(marginReleased, pos.EntryPrice, quantity);

        pos.Reduce(quantity, marginReleased);
        if (pos.Quantity == 0) _shortPositions.Remove(pos);
        _lastUpdated = DateTime.UtcNow;
        return result;
    }

    public ShortPosition? FindShortPosition(Guid assetId) =>
        _shortPositions.FirstOrDefault(s => s.AssetId == assetId);

    public decimal GetTotalValue(List<Asset> allAssets) =>
        _cashBalance + GetHoldingsValue(allAssets) + GetShortPositionsValue(allAssets);

    public decimal GetShortPositionsValue(List<Asset> allAssets) =>
        _shortPositions.Sum(s =>
        {
            var a = allAssets.FirstOrDefault(x => x.Id == s.AssetId);
            var current = a?.CurrentPrice ?? s.EntryPrice;
            return s.Margin + s.GetUnrealizedPnl(current);
        });

    public decimal GetHoldingsValue(List<Asset> allAssets) =>
        _holdings.Sum(h =>
        {
            var a = allAssets.FirstOrDefault(x => x.Id == h.AssetId);
            if (a == null)
            {
                LoggerService.Warning($"Portfolio {Id}: holding references unknown asset {h.AssetId} ({h.AssetSymbol}); valued at $0");
                return 0m;
            }
            return h.Quantity * a.CurrentPrice;
        });
}
