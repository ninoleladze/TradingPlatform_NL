namespace TradingPlatform.Services;

public class RiskReport
{
    public decimal TotalPortfolioValue { get; set; }
    public decimal CashBalance { get; set; }
    public decimal HoldingsValue { get; set; }
    public decimal DiversificationIndex { get; set; }
    public string LargestHoldingSymbol { get; set; } = string.Empty;
    public decimal LargestHoldingValue { get; set; }
    public decimal ConcentrationExposure { get; set; }
    public bool IsHighRisk { get; set; }
    public List<TypeAllocation> AllocationByType { get; set; } = [];
}
