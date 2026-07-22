namespace TradingPlatform.Models;

public class Crypto : Asset
{
    public decimal CirculatingSupply { get; init; }
    public decimal MaxSupply         { get; init; }
    public decimal MarketDominance   { get; init; }
    public string  Blockchain        { get; init; } = string.Empty;
    public bool    IsProofOfStake    { get; init; }

    public Crypto() { AssetType = AssetType.Crypto; }

    public decimal MarketCap   => CurrentPrice * CirculatingSupply;
    public decimal SupplyRatio => MaxSupply == 0 ? 0 : CirculatingSupply / MaxSupply;

    public override string GetDisplayInfo() =>
        $"{Symbol,-6} | {Name,-20} | ${CurrentPrice,12:F4} | {PriceChangePercent:+0.00;-0.00}% | Dom:{MarketDominance:F2}%";

    public override string GetDetailedInfo() =>
        $"Crypto: {Name} ({Symbol})\n" +
        $"  Blockchain:         {Blockchain}\n" +
        $"  Current Price:      ${CurrentPrice:F4}\n" +
        $"  Circulating Supply: {CirculatingSupply:N0}\n" +
        $"  Max Supply:         {(MaxSupply == 0 ? "Unlimited" : MaxSupply.ToString("N0"))}\n" +
        $"  Market Cap:         ${MarketCap / 1_000_000_000m:F2}B\n" +
        $"  Market Dominance:   {MarketDominance:F2}%\n" +
        $"  Consensus:          {(IsProofOfStake ? "Proof of Stake" : "Proof of Work")}";

    public override string ToString() =>
        $"[CRYPTO] {Symbol} | ${CurrentPrice:F4} | Supply:{CirculatingSupply:N0} | Dom:{MarketDominance:F2}%";
}
