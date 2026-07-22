namespace TradingPlatform.Validators;

public class TradeInput
{
    public string AssetSymbol { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public bool AssetExists { get; set; }
}
