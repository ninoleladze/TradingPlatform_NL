namespace TradingPlatform.Tests.Models;

public class TraderTests
{
    private static Trader MakeTrader() => new() { InitialBalance = 10_000m };

    private static PendingOrder MakeOrder(string symbol = "BTC") => new()
    {
        AssetId      = Guid.NewGuid().ToString(),
        AssetSymbol  = symbol,
        Type         = OrderType.StopLoss,
        TriggerPrice = 50_000m,
        Quantity     = 1m
    };

    [Fact]
    public void Constructor_SetsRole_ToTrader()
    {
        var t = MakeTrader();
        t.Role.Should().Be(UserRole.Trader);
    }

    [Fact]
    public void RecordTrade_IncrementsTotalTrades()
    {
        var t = MakeTrader();
        t.RecordTrade(100m);
        t.TotalTrades.Should().Be(1);
    }

    [Fact]
    public void RecordTrade_AccumulatesProfitLoss()
    {
        var t = MakeTrader();
        t.RecordTrade(200m);
        t.RecordTrade(-50m);
        t.TotalProfitLoss.Should().Be(150m);
    }

    [Fact]
    public void RecordTrade_ZeroProfit_StillIncrementsTrades()
    {
        var t = MakeTrader();
        t.RecordTrade(0m);
        t.TotalTrades.Should().Be(1);
        t.TotalProfitLoss.Should().Be(0m);
    }

    [Fact]
    public void AddOrder_AppearsInPendingOrders()
    {
        var t = MakeTrader();
        t.AddOrder(MakeOrder("ETH"));
        t.PendingOrders.Should().HaveCount(1);
        t.PendingOrders[0].AssetSymbol.Should().Be("ETH");
    }

    [Fact]
    public void AddOrder_MultipleOrders_AllPresent()
    {
        var t = MakeTrader();
        t.AddOrder(MakeOrder("BTC"));
        t.AddOrder(MakeOrder("ETH"));
        t.AddOrder(MakeOrder("SOL"));
        t.PendingOrders.Should().HaveCount(3);
    }

    [Fact]
    public void CancelOrder_RemovesOrder_ByIdAndReturnsTrue()
    {
        var t     = MakeTrader();
        var order = MakeOrder();
        t.AddOrder(order);
        var result = t.CancelOrder(order.Id);
        result.Should().BeTrue();
        t.PendingOrders.Should().BeEmpty();
    }

    [Fact]
    public void CancelOrder_OnlyRemovesMatchingOrder()
    {
        var t  = MakeTrader();
        var o1 = MakeOrder("BTC");
        var o2 = MakeOrder("ETH");
        t.AddOrder(o1);
        t.AddOrder(o2);
        t.CancelOrder(o1.Id);
        t.PendingOrders.Should().HaveCount(1);
        t.PendingOrders[0].AssetSymbol.Should().Be("ETH");
    }

    [Fact]
    public void CancelOrder_ReturnsFalse_WhenIdNotFound()
    {
        var t      = MakeTrader();
        var result = t.CancelOrder(Guid.NewGuid());
        result.Should().BeFalse();
    }

    [Fact]
    public void GetFeeRate_IsStandardRate_WhenNotVip()
    {
        var t = MakeTrader();
        t.GetFeeRate().Should().Be(0.001m);
    }

    [Fact]
    public void GetFeeRate_IsReducedRate_WhenVip()
    {
        var t = MakeTrader();
        t.PromoteToVip();
        t.GetFeeRate().Should().Be(0.0005m);
    }

    [Fact]
    public void PendingOrders_IsReadOnlyList_CannotBeReplacedFromOutside()
    {
        var t = MakeTrader();
        t.PendingOrders.Should().BeAssignableTo<IReadOnlyList<PendingOrder>>();
    }
}
