using TradingPlatform.Models;

namespace TradingPlatform.Services;

public class TypeAllocation
{
    public AssetType AssetType { get; set; }
    public int Count { get; set; }
    public decimal TotalValue { get; set; }
}
