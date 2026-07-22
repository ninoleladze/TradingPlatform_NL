namespace TradingPlatform.Validators;

public class MarketNewsInput
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal ImpactPercent { get; set; }
    public string AffectedAssetSymbol { get; set; } = string.Empty;
}
