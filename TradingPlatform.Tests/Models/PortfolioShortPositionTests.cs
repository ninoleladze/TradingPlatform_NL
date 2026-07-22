namespace TradingPlatform.Tests.Models;

public class PortfolioShortPositionTests
{
    private static Guid _userId = Guid.NewGuid();

    private static Stock MakeAsset(decimal price) =>
        new() { Symbol = "TST", Name = "Test", AssetType = AssetType.Stock,
                CurrentPrice = price, PreviousPrice = price };

    private static Portfolio EmptyPortfolio(decimal cash = 1000m) =>
        new() { UserId = _userId, CashBalance = cash };

    [Fact]
    public void OpenShort_AddsPosition_ReturnsTrue()
    {
        var p = EmptyPortfolio();
        var asset = MakeAsset(100m);
        var result = p.OpenShort(asset.Id, asset.Symbol, asset.Name, 10m, 100m, 500m);
        result.Should().BeTrue();
        p.ShortPositions.Should().HaveCount(1);
        p.ShortPositions[0].Quantity.Should().Be(10m);
        p.ShortPositions[0].EntryPrice.Should().Be(100m);
        p.ShortPositions[0].Margin.Should().Be(500m);
    }

    [Fact]
    public void OpenShort_DuplicateAsset_ReturnsFalse()
    {
        var p = EmptyPortfolio();
        var asset = MakeAsset(100m);
        p.OpenShort(asset.Id, asset.Symbol, asset.Name, 10m, 100m, 500m);
        var result = p.OpenShort(asset.Id, asset.Symbol, asset.Name, 5m, 110m, 275m);
        result.Should().BeFalse();
        p.ShortPositions.Should().HaveCount(1);
    }

    [Fact]
    public void OpenShort_NonPositiveQuantity_ReturnsFalse()
    {
        var p = EmptyPortfolio();
        var asset = MakeAsset(100m);
        p.OpenShort(asset.Id, asset.Symbol, asset.Name, 0m, 100m, 0m).Should().BeFalse();
        p.ShortPositions.Should().BeEmpty();
    }

    [Fact]
    public void CloseShort_FullClose_RemovesPositionAndReturnsResult()
    {
        var p = EmptyPortfolio();
        var asset = MakeAsset(100m);
        p.OpenShort(asset.Id, asset.Symbol, asset.Name, 10m, 100m, 500m);

        var result = p.CloseShort(asset.Id, 10m);

        result.Should().NotBeNull();
        result!.MarginReleased.Should().Be(500m);
        result.EntryPrice.Should().Be(100m);
        result.Quantity.Should().Be(10m);
        p.ShortPositions.Should().BeEmpty();
    }

    [Fact]
    public void CloseShort_PartialClose_ReducesQuantityAndMarginProportionally()
    {
        var p = EmptyPortfolio();
        var asset = MakeAsset(100m);
        p.OpenShort(asset.Id, asset.Symbol, asset.Name, 10m, 100m, 500m);

        var result = p.CloseShort(asset.Id, 4m);

        result.Should().NotBeNull();
        result!.MarginReleased.Should().Be(200m);
        p.ShortPositions.Should().HaveCount(1);
        p.ShortPositions[0].Quantity.Should().Be(6m);
        p.ShortPositions[0].Margin.Should().Be(300m);
    }

    [Fact]
    public void CloseShort_NoPosition_ReturnsNull()
    {
        var p = EmptyPortfolio();
        var result = p.CloseShort(Guid.NewGuid(), 1m);
        result.Should().BeNull();
    }

    [Fact]
    public void CloseShort_MoreThanOpenQuantity_ReturnsNull()
    {
        var p = EmptyPortfolio();
        var asset = MakeAsset(100m);
        p.OpenShort(asset.Id, asset.Symbol, asset.Name, 5m, 100m, 250m);

        var result = p.CloseShort(asset.Id, 10m);

        result.Should().BeNull();
        p.ShortPositions[0].Quantity.Should().Be(5m);
    }

    [Fact]
    public void CloseShort_NonPositiveQuantity_ReturnsNull()
    {
        var p = EmptyPortfolio();
        var asset = MakeAsset(100m);
        p.OpenShort(asset.Id, asset.Symbol, asset.Name, 5m, 100m, 250m);

        p.CloseShort(asset.Id, 0m).Should().BeNull();
    }

    [Fact]
    public void FindShortPosition_ReturnsNull_WhenNotFound()
    {
        var p = EmptyPortfolio();
        p.FindShortPosition(Guid.NewGuid()).Should().BeNull();
    }

    [Fact]
    public void GetShortPositionsValue_ReflectsUnrealizedProfit_WhenPriceDrops()
    {
        var p = EmptyPortfolio();
        var asset = MakeAsset(100m);
        p.OpenShort(asset.Id, asset.Symbol, asset.Name, 10m, 100m, 500m);

        asset.UpdatePrice(80m);
        var value = p.GetShortPositionsValue([asset]);

        value.Should().Be(700m);
    }

    [Fact]
    public void GetShortPositionsValue_ReflectsUnrealizedLoss_WhenPriceRises()
    {
        var p = EmptyPortfolio();
        var asset = MakeAsset(100m);
        p.OpenShort(asset.Id, asset.Symbol, asset.Name, 10m, 100m, 500m);

        asset.UpdatePrice(120m);
        var value = p.GetShortPositionsValue([asset]);

        value.Should().Be(300m);
    }

    [Fact]
    public void GetTotalValue_IncludesShortPositionsValue()
    {
        var p = EmptyPortfolio(9500m);
        var asset = MakeAsset(100m);
        p.OpenShort(asset.Id, asset.Symbol, asset.Name, 10m, 100m, 500m);

        asset.UpdatePrice(80m);
        var total = p.GetTotalValue([asset]);

        total.Should().Be(10200m);
    }

    [Fact]
    public void ShortPositions_ExposedAs_IReadOnlyList()
    {
        var p = EmptyPortfolio();
        p.ShortPositions.Should().BeAssignableTo<IReadOnlyList<ShortPosition>>();
    }
}
