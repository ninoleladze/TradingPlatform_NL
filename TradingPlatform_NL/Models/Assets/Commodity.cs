namespace TradingPlatform.Models;

public class Commodity : Asset
{
    public string  Unit              { get; init; } = string.Empty;
    public decimal StorageCostPerMonth { get; init; }
    public string  Origin            { get; init; } = string.Empty;
    public decimal AnnualProduction  { get; init; }
    public bool    IsRenewable       { get; init; }

    public Commodity() { AssetType = AssetType.Commodity; }

    public decimal AnnualStorageCost => StorageCostPerMonth * 12m;

    public override string GetDisplayInfo() =>
        $"{Symbol,-6} | {Name,-20} | ${CurrentPrice,10:F2}/{Unit,-4} | {PriceChangePercent:+0.00;-0.00}% | Storage:${StorageCostPerMonth:F2}/mo";

    public override string GetDetailedInfo() =>
        $"Comm.:  {Name} ({Symbol})\n" +
        $"  Unit:              per {Unit}\n" +
        $"  Current Price:     ${CurrentPrice:F2}\n" +
        $"  Origin:            {Origin}\n" +
        $"  Annual Production: {AnnualProduction:N0} {Unit}\n" +
        $"  Storage Cost:      ${StorageCostPerMonth:F2}/month\n" +
        $"  Renewable:         {(IsRenewable ? "Yes" : "No")}";

    public override string ToString() =>
        $"[COMMODITY] {Symbol} | ${CurrentPrice:F2}/{Unit} | Storage:${StorageCostPerMonth:F2}/mo | {Origin}";
}
