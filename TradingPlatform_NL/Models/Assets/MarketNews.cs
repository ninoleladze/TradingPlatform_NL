namespace TradingPlatform.Models;

public class MarketNews
{
    public Guid     Id                    { get; init; } = Guid.NewGuid();
    public string   Title                 { get; init; } = string.Empty;
    public string   Description           { get; init; } = string.Empty;
    public string   AuthorEmail           { get; init; } = string.Empty;
    public decimal  ImpactPercent         { get; init; }
    public Guid?    AffectedAssetId       { get; init; }
    public string   AffectedAssetSymbol   { get; init; } = string.Empty;
    public bool     Applied               { get; init; }
    public DateTime PublishedAt           { get; init; } = DateTime.UtcNow;

    public NewsImpact GetImpactCategory() => ImpactPercent switch
    {
        > 0 => NewsImpact.Positive,
        < 0 => NewsImpact.Negative,
        _   => NewsImpact.Neutral
    };

    public override string ToString() =>
        $"[{PublishedAt:yyyy-MM-dd HH:mm}] {Title} | Impact:{ImpactPercent:+0.0;-0.0}% on {AffectedAssetSymbol}";
}
