using TradingPlatform.Models;

namespace TradingPlatform.Services;

public class RiskService
{
    public RiskReport Analyze(User user, Portfolio portfolio, List<Asset> allAssets)
    {
        var totalValue = portfolio.GetTotalValue(allAssets);
        var holdingsValue = portfolio.GetHoldingsValue(allAssets);

        var assetTypeCount = portfolio.Holdings
            .Select(h => h.AssetType)
            .Distinct()
            .Count();

        var diversificationIndex = assetTypeCount / 4.0m;

        var largestHolding = portfolio.Holdings
            .Select(h => new
            {
                h.AssetSymbol,
                Value = allAssets.FirstOrDefault(a => a.Id == h.AssetId) is Asset a
                    ? h.Quantity * a.CurrentPrice : 0m
            })
            .OrderByDescending(x => x.Value)
            .FirstOrDefault();

        var exposure = totalValue == 0 ? 0m : (largestHolding?.Value ?? 0m) / totalValue;

        var holdingsByType = portfolio.Holdings
            .GroupBy(h => h.AssetType)
            .Select(g => new TypeAllocation
            {
                AssetType = g.Key,
                Count = g.Count(),
                TotalValue = g.Sum(h =>
                {
                    var asset = allAssets.FirstOrDefault(a => a.Id == h.AssetId);
                    return asset == null ? 0m : h.Quantity * asset.CurrentPrice;
                })
            })
            .OrderByDescending(x => x.TotalValue)
            .ToList();

        return new RiskReport
        {
            TotalPortfolioValue = totalValue,
            CashBalance = portfolio.CashBalance,
            HoldingsValue = holdingsValue,
            DiversificationIndex = diversificationIndex,
            LargestHoldingSymbol = largestHolding?.AssetSymbol ?? "N/A",
            LargestHoldingValue = largestHolding?.Value ?? 0m,
            ConcentrationExposure = exposure,
            IsHighRisk = exposure > 0.5m,
            AllocationByType = holdingsByType
        };
    }
}
