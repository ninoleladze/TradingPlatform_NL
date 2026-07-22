using System.Text.Json.Serialization;

namespace TradingPlatform.Models;

public class Trader : User
{
    private int     _totalTrades;
    private decimal _totalProfitLoss;
    private bool    _marginEnabled;
    private decimal _marginLimit = 5_000m;
    private List<PendingOrder> _pendingOrders = [];

    [JsonInclude] public int     TotalTrades     { get => _totalTrades;     private set => _totalTrades     = value; }
    [JsonInclude] public decimal TotalProfitLoss { get => _totalProfitLoss; private set => _totalProfitLoss = value; }
    [JsonInclude] public bool    MarginEnabled   { get => _marginEnabled;   private set => _marginEnabled   = value; }
    [JsonInclude] public decimal MarginLimit     { get => _marginLimit;     private set => _marginLimit     = value; }

    [JsonIgnore]
    public IReadOnlyList<PendingOrder> PendingOrders => _pendingOrders;

    [JsonInclude, JsonPropertyName("PendingOrders")]
    private List<PendingOrder> PendingOrdersData { get => _pendingOrders; set => _pendingOrders = value ?? []; }

    public Trader()
    {
        Role = UserRole.Trader;
    }

    public void RecordTrade(decimal profitLoss)
    {
        _totalTrades++;
        _totalProfitLoss += profitLoss;
    }

    public void EnableMargin(decimal limit = 5_000m)
    {
        _marginEnabled = true;
        _marginLimit   = limit;
    }

    public void AddOrder(PendingOrder order)     => _pendingOrders.Add(order);

    public bool CancelOrder(Guid orderId)
    {
        var order = _pendingOrders.FirstOrDefault(o => o.Id == orderId);
        return order != null && _pendingOrders.Remove(order);
    }

    public decimal GetFeeRate() => IsVip ? 0.0005m : 0.001m;

    public override string GetRoleDisplay() => _marginEnabled ? "Margin Trader" : "Standard Trader";
    public override string GetWelcomeMessage() =>
        $"Welcome, {Username}! Trades: {_totalTrades} | P&L: ${_totalProfitLoss:+0.00;-0.00;0.00}";

    public override string ToString() =>
        $"[TRADER] {Username} | Trades:{_totalTrades} | P&L:${_totalProfitLoss:F2} | Margin:{_marginEnabled}";
}
