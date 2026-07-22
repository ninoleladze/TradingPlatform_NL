using System.Text.Json.Serialization;

namespace TradingPlatform.Models;

public class Investor : User
{
    private InvestmentStrategy _strategy              = InvestmentStrategy.Conservative;
    private decimal            _targetAnnualReturn    = 10m;
    private int                _investmentHorizonMonths = 12;
    private bool               _autoRebalance;
    private DateTime           _lastReportDate;

    [JsonInclude] public InvestmentStrategy Strategy                { get => _strategy;               private set => _strategy               = value; }
    [JsonInclude] public decimal            TargetAnnualReturn      { get => _targetAnnualReturn;     private set => _targetAnnualReturn     = value; }
    [JsonInclude] public int                InvestmentHorizonMonths { get => _investmentHorizonMonths; private set => _investmentHorizonMonths = value; }
    [JsonInclude] public bool               AutoRebalance           { get => _autoRebalance;           private set => _autoRebalance           = value; }
    [JsonInclude] public DateTime           LastReportDate          { get => _lastReportDate;          private set => _lastReportDate          = value; }

    public Investor()
    {
        Role = UserRole.Investor;
    }

    public void SetStrategy(InvestmentStrategy strategy, decimal targetReturn, int horizonMonths)
    {
        _strategy               = strategy;
        _targetAnnualReturn     = targetReturn;
        _investmentHorizonMonths = horizonMonths;
    }

    public void EnableAutoRebalance()  => _autoRebalance = true;
    public void DisableAutoRebalance() => _autoRebalance = false;
    public void RecordReport()         => _lastReportDate = DateTime.UtcNow;

    public decimal GetWithdrawalLimit() => KycLevel switch
    {
        KycLevel.Basic    => 1_000m,
        KycLevel.Standard => 10_000m,
        KycLevel.Premium  => decimal.MaxValue,
        _                 => 1_000m
    };

    public override string GetRoleDisplay() => $"Long-Term Investor ({_strategy})";
    public override string GetWelcomeMessage() =>
        $"Welcome, {Username}! Strategy: {_strategy} | Target Return: {_targetAnnualReturn}% p.a.";

    public override string ToString() =>
        $"[INVESTOR] {Username} | Strategy:{_strategy} | Target:{_targetAnnualReturn}% | Horizon:{_investmentHorizonMonths}mo";
}
