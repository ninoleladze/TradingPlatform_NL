using System.Text.Json.Serialization;

namespace TradingPlatform.Models;

public class HistoricalPrice
{
    private List<PricePoint> _priceHistory = [];

    public Guid   AssetId     { get; init; }
    public string AssetSymbol { get; init; } = string.Empty;

    [JsonIgnore]
    public IReadOnlyList<PricePoint> PriceHistory => _priceHistory;

    [JsonInclude, JsonPropertyName("PriceHistory")]
    private List<PricePoint> PriceHistoryData { get => _priceHistory; set => _priceHistory = value ?? []; }

    public void AddPrice(decimal price)
    {
        _priceHistory.Add(new PricePoint { Price = price, RecordedAt = DateTime.UtcNow });
        if (_priceHistory.Count > 30)
            _priceHistory.RemoveAt(0);
    }
}
