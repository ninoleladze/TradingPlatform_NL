namespace TradingPlatform.Models;

public class Stock : Asset
{
    public decimal MarketCap        { get; init; }
    public decimal DividendYield    { get; init; }
    public string  Exchange         { get; init; } = string.Empty;
    public string  Sector           { get; init; } = string.Empty;
    public decimal EarningsPerShare { get; init; }

    public Stock() { AssetType = AssetType.Stock; }

    public override string GetDisplayInfo() =>
        $"{Symbol,-6} | {Name,-20} | ${CurrentPrice,10:F2} | {PriceChangePercent:+0.00;-0.00}% | {Exchange} | Div:{DividendYield:F2}%";

    public override string GetDetailedInfo() =>
        $"Stock:  {Name} ({Symbol})\n" +
        $"  Exchange:       {Exchange}\n" +
        $"  Sector:         {Sector}\n" +
        $"  Current Price:  ${CurrentPrice:F2}\n" +
        $"  Market Cap:     ${MarketCap / 1_000_000_000m:F2}B\n" +
        $"  Dividend Yield: {DividendYield:F2}%\n" +
        $"  EPS:            ${EarningsPerShare:F2}";

    public override string ToString() =>
        $"[STOCK] {Symbol} | {Exchange} | ${CurrentPrice:F2} | Cap:${MarketCap / 1_000_000_000m:F1}B | Div:{DividendYield:F2}%";
}
