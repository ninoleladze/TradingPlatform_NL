namespace TradingPlatform.Tests.Models;

public class AssetTests
{
    private static Stock MakeStock(decimal price = 100m, decimal prevPrice = 90m) =>
        new() { Symbol = "TST", Name = "Test Stock", AssetType = AssetType.Stock,
                CurrentPrice = price, PreviousPrice = prevPrice };

    [Fact]
    public void UpdatePrice_SetsCurrentPriceToNewValue()
    {
        var stock = MakeStock(100m);
        stock.UpdatePrice(150m);
        stock.CurrentPrice.Should().Be(150m);
    }

    [Fact]
    public void UpdatePrice_SnapshotsOldCurrentAsPreviousPrice()
    {
        var stock = MakeStock(100m, 80m);
        stock.UpdatePrice(120m);
        stock.PreviousPrice.Should().Be(100m);
    }

    [Fact]
    public void UpdatePrice_ClampsToMinimumOf001()
    {
        var stock = MakeStock(100m);
        stock.UpdatePrice(-999m);
        stock.CurrentPrice.Should().Be(0.01m);
    }

    [Fact]
    public void UpdatePrice_AcceptsExactlyMinimum()
    {
        var stock = MakeStock(100m);
        stock.UpdatePrice(0.01m);
        stock.CurrentPrice.Should().Be(0.01m);
    }

    [Fact]
    public void ApplyPriceChangePct_PositivePercentage_IncreasesPrice()
    {
        var stock = MakeStock(100m);
        stock.ApplyPriceChangePct(0.10m);
        stock.CurrentPrice.Should().Be(110m);
    }

    [Fact]
    public void ApplyPriceChangePct_NegativePercentage_DecreasesPrice()
    {
        var stock = MakeStock(200m);
        stock.ApplyPriceChangePct(-0.25m);
        stock.CurrentPrice.Should().Be(150m);
    }

    [Fact]
    public void ApplyPriceChangePct_ZeroPercent_LeavesPrice_Unchanged()
    {
        var stock = MakeStock(100m);
        stock.ApplyPriceChangePct(0m);
        stock.CurrentPrice.Should().Be(100m);
    }

    [Fact]
    public void ApplyPriceChangePct_Also_SnapshotsPreviousPrice()
    {
        var stock = MakeStock(100m, 50m);
        stock.ApplyPriceChangePct(0.05m);
        stock.PreviousPrice.Should().Be(100m);
    }

    [Fact]
    public void PriceChange_ReturnsCurrentMinusPrevious()
    {
        var stock = MakeStock(110m, 100m);
        stock.PriceChange.Should().Be(10m);
    }

    [Fact]
    public void PriceChangePercent_CalculatesCorrectly()
    {
        var stock = MakeStock(110m, 100m);
        stock.PriceChangePercent.Should().BeApproximately(10m, 0.001m);
    }

    [Fact]
    public void PriceChangePercent_IsZero_WhenPreviousPriceIsZero()
    {
        var stock = MakeStock(100m, 0m);
        stock.PriceChangePercent.Should().Be(0m);
    }

    [Fact]
    public void Deactivate_SetsIsActiveToFalse()
    {
        var stock = MakeStock();
        stock.IsActive.Should().BeTrue();
        stock.Deactivate();
        stock.IsActive.Should().BeFalse();
    }

    [Fact]
    public void CurrentPrice_CanOnlyBeChangedVia_UpdatePrice()
    {
        var a = MakeStock(100m);
        var b = MakeStock(100m);

        a.UpdatePrice(200m);

        a.CurrentPrice.Should().Be(200m);
        b.CurrentPrice.Should().Be(100m);
    }
}
