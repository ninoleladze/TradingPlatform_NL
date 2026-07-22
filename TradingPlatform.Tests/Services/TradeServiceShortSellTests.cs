namespace TradingPlatform.Tests.Services;

public class TradeServiceShortSellTests : IDisposable
{
    private readonly string _tempDir;
    private readonly AuthService _auth;
    private readonly TradeService _trade;

    public TradeServiceShortSellTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"tp_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        Directory.CreateDirectory(Path.Combine(_tempDir, "Data"));
        Directory.SetCurrentDirectory(_tempDir);

        _auth  = new AuthService(null!, 10_000m);
        _trade = new TradeService(null!, _auth, 0.001m, 0.0005m);
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }

    private static Trader MakeTrader(decimal balance = 10_000m) => new() { InitialBalance = balance };

    private static Stock MakeAsset(decimal price) =>
        new() { Symbol = "TST", Name = "Test", AssetType = AssetType.Stock,
                CurrentPrice = price, PreviousPrice = price };

    [Fact]
    public void ShortSell_Success_DebitsHalfNotionalAsMargin()
    {
        var trader = MakeTrader();
        var asset  = MakeAsset(100m);

        var result = _trade.ShortSell(trader, asset, 10m);

        result.Should().BeTrue();
        _trade.GetPortfolio(trader).CashBalance.Should().Be(9_500m);
    }

    [Fact]
    public void ShortSell_Success_OpensTrackedPosition()
    {
        var trader = MakeTrader();
        var asset  = MakeAsset(100m);

        _trade.ShortSell(trader, asset, 10m);

        var portfolio = _trade.GetPortfolio(trader);
        var position  = portfolio.FindShortPosition(asset.Id);
        position.Should().NotBeNull();
        position!.Quantity.Should().Be(10m);
        position.EntryPrice.Should().Be(100m);
        position.Margin.Should().Be(500m);
    }

    [Fact]
    public void ShortSell_InsufficientMargin_ReturnsFalse()
    {
        var trader = MakeTrader(50m);
        var asset  = MakeAsset(100m);

        var result = _trade.ShortSell(trader, asset, 10m);

        result.Should().BeFalse();
        _trade.GetPortfolio(trader).CashBalance.Should().Be(50m);
    }

    [Fact]
    public void ShortSell_SecondShortOnSameAsset_ReturnsFalse()
    {
        var trader = MakeTrader();
        var asset  = MakeAsset(100m);

        _trade.ShortSell(trader, asset, 5m).Should().BeTrue();
        var result = _trade.ShortSell(trader, asset, 5m);

        result.Should().BeFalse();
        _trade.GetPortfolio(trader).FindShortPosition(asset.Id)!.Quantity.Should().Be(5m);
    }

    [Fact]
    public void ShortSell_NonPositiveQuantity_ReturnsFalse()
    {
        var trader = MakeTrader();
        var asset  = MakeAsset(100m);

        _trade.ShortSell(trader, asset, 0m).Should().BeFalse();
    }

    [Fact]
    public void ShortSell_NonTraderUser_ReturnsFalse()
    {
        var investor = new Investor { InitialBalance = 10_000m };
        var asset    = MakeAsset(100m);

        var result = _trade.ShortSell(investor, asset, 10m);

        result.Should().BeFalse();
    }

    [Fact]
    public void CoverShort_PriceDropped_RealizesProfitAndReturnsMargin()
    {
        var trader = MakeTrader();
        var asset  = MakeAsset(100m);
        _trade.ShortSell(trader, asset, 10m);

        asset.UpdatePrice(80m);
        var result = _trade.CoverShort(trader, asset, 10m);

        result.Should().BeTrue();
        _trade.GetPortfolio(trader).CashBalance.Should().Be(10_199.2m);
        _trade.GetPortfolio(trader).FindShortPosition(asset.Id).Should().BeNull();
    }

    [Fact]
    public void CoverShort_PriceRose_RealizesLossWithinMargin()
    {
        var trader = MakeTrader();
        var asset  = MakeAsset(100m);
        _trade.ShortSell(trader, asset, 10m);

        asset.UpdatePrice(120m);
        _trade.CoverShort(trader, asset, 10m);

        _trade.GetPortfolio(trader).CashBalance.Should().Be(9_798.8m);
    }

    [Fact]
    public void CoverShort_PartialCover_LeavesRemainderOpen()
    {
        var trader = MakeTrader();
        var asset  = MakeAsset(100m);
        _trade.ShortSell(trader, asset, 10m);

        var result = _trade.CoverShort(trader, asset, 4m);

        result.Should().BeTrue();
        var position = _trade.GetPortfolio(trader).FindShortPosition(asset.Id);
        position.Should().NotBeNull();
        position!.Quantity.Should().Be(6m);
    }

    [Fact]
    public void CoverShort_NoOpenPosition_ReturnsFalse()
    {
        var trader = MakeTrader();
        var asset  = MakeAsset(100m);

        var result = _trade.CoverShort(trader, asset, 1m);

        result.Should().BeFalse();
    }

    [Fact]
    public void CoverShort_MoreThanOpenQuantity_ReturnsFalse()
    {
        var trader = MakeTrader();
        var asset  = MakeAsset(100m);
        _trade.ShortSell(trader, asset, 5m);

        var result = _trade.CoverShort(trader, asset, 10m);

        result.Should().BeFalse();
    }

    [Fact]
    public void CoverShort_RecordsTradeAndUpdatesTraderStats()
    {
        var trader = MakeTrader();
        var asset  = MakeAsset(100m);
        _trade.ShortSell(trader, asset, 10m);

        asset.UpdatePrice(80m);
        _trade.CoverShort(trader, asset, 10m);

        trader.TotalTrades.Should().Be(1);
        trader.TotalProfitLoss.Should().Be(199.2m);
    }

    [Fact]
    public void GetPortfolio_TotalValue_ReflectsOpenShortExposure()
    {
        var trader = MakeTrader();
        var asset  = MakeAsset(100m);
        _trade.ShortSell(trader, asset, 10m);

        asset.UpdatePrice(80m);
        var total = _trade.GetPortfolio(trader).GetTotalValue([asset]);

        total.Should().Be(10_200m);
    }
}
