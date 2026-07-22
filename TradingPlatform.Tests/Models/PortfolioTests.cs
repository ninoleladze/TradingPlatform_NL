namespace TradingPlatform.Tests.Models;

public class PortfolioTests
{
    private static Guid _userId = Guid.NewGuid();

    private static Stock MakeAsset(decimal price) =>
        new() { Symbol = "TST", Name = "Test", AssetType = AssetType.Stock,
                CurrentPrice = price, PreviousPrice = price };

    private static Portfolio EmptyPortfolio(decimal cash = 1000m) =>
        new() { UserId = _userId, CashBalance = cash };

    [Fact]
    public void Credit_IncreasesBalance()
    {
        var p = EmptyPortfolio(500m);
        p.Credit(250m);
        p.CashBalance.Should().Be(750m);
    }

    [Fact]
    public void Credit_CanBeCalledMultipleTimes()
    {
        var p = EmptyPortfolio(0m);
        p.Credit(100m);
        p.Credit(200m);
        p.CashBalance.Should().Be(300m);
    }

    [Fact]
    public void Debit_DecreasesBalance_AndReturnsTrue()
    {
        var p = EmptyPortfolio(1000m);
        var result = p.Debit(400m);
        result.Should().BeTrue();
        p.CashBalance.Should().Be(600m);
    }

    [Fact]
    public void Debit_ReturnsFalse_WhenInsufficientFunds()
    {
        var p = EmptyPortfolio(100m);
        var result = p.Debit(200m);
        result.Should().BeFalse();
    }

    [Fact]
    public void Debit_DoesNotChangeBalance_WhenInsufficient()
    {
        var p = EmptyPortfolio(100m);
        p.Debit(200m);
        p.CashBalance.Should().Be(100m);
    }

    [Fact]
    public void Debit_ExactBalance_Succeeds()
    {
        var p = EmptyPortfolio(500m);
        var result = p.Debit(500m);
        result.Should().BeTrue();
        p.CashBalance.Should().Be(0m);
    }

    [Fact]
    public void AddOrUpdateHolding_NewAsset_AddsToHoldings()
    {
        var p     = EmptyPortfolio();
        var asset = MakeAsset(100m);
        p.AddOrUpdateHolding(_userId, asset, 5m, 100m);
        p.Holdings.Should().HaveCount(1);
        p.Holdings[0].AssetSymbol.Should().Be("TST");
        p.Holdings[0].Quantity.Should().Be(5m);
    }

    [Fact]
    public void AddOrUpdateHolding_ExistingAsset_MergesQuantity()
    {
        var p     = EmptyPortfolio();
        var asset = MakeAsset(100m);
        p.AddOrUpdateHolding(_userId, asset, 3m, 100m);
        p.AddOrUpdateHolding(_userId, asset, 2m, 100m);
        p.Holdings.Should().HaveCount(1);
        p.Holdings[0].Quantity.Should().Be(5m);
    }

    [Fact]
    public void AddOrUpdateHolding_ExistingAsset_RecalculatesWeightedAverage()
    {
        var p     = EmptyPortfolio();
        var asset = MakeAsset(100m);
        p.AddOrUpdateHolding(_userId, asset, 3m, 100m);
        p.AddOrUpdateHolding(_userId, asset, 2m, 150m);
        p.Holdings[0].AverageBuyPrice.Should().BeApproximately(120m, 0.001m);
    }

    [Fact]
    public void AddOrUpdateHolding_DifferentAssets_AddsSeparateHoldings()
    {
        var p  = EmptyPortfolio();
        var a1 = new Stock { Symbol = "A", Name = "A", AssetType = AssetType.Stock, CurrentPrice = 10m, PreviousPrice = 10m };
        var a2 = new Stock { Symbol = "B", Name = "B", AssetType = AssetType.Stock, CurrentPrice = 20m, PreviousPrice = 20m };
        p.AddOrUpdateHolding(_userId, a1, 1m, 10m);
        p.AddOrUpdateHolding(_userId, a2, 1m, 20m);
        p.Holdings.Should().HaveCount(2);
    }

    [Fact]
    public void ReduceHolding_DecreasesQuantity()
    {
        var p     = EmptyPortfolio();
        var asset = MakeAsset(100m);
        p.AddOrUpdateHolding(_userId, asset, 10m, 100m);
        var result = p.ReduceHolding(asset.Id, 4m);
        result.Should().BeTrue();
        p.Holdings[0].Quantity.Should().Be(6m);
    }

    [Fact]
    public void ReduceHolding_FullQuantity_RemovesHoldingFromList()
    {
        var p     = EmptyPortfolio();
        var asset = MakeAsset(100m);
        p.AddOrUpdateHolding(_userId, asset, 5m, 100m);
        p.ReduceHolding(asset.Id, 5m);
        p.Holdings.Should().BeEmpty();
    }

    [Fact]
    public void ReduceHolding_ReturnsFalse_WhenHoldingNotFound()
    {
        var p      = EmptyPortfolio();
        var result = p.ReduceHolding(Guid.NewGuid(), 1m);
        result.Should().BeFalse();
    }

    [Fact]
    public void ReduceHolding_ReturnsFalse_WhenInsufficientQuantity()
    {
        var p     = EmptyPortfolio();
        var asset = MakeAsset(100m);
        p.AddOrUpdateHolding(_userId, asset, 2m, 100m);
        var result = p.ReduceHolding(asset.Id, 5m);
        result.Should().BeFalse();
        p.Holdings[0].Quantity.Should().Be(2m);
    }

    [Fact]
    public void FindHolding_ReturnsCorrectHolding()
    {
        var p     = EmptyPortfolio();
        var asset = MakeAsset(100m);
        p.AddOrUpdateHolding(_userId, asset, 3m, 100m);
        var found = p.FindHolding(asset.Id);
        found.Should().NotBeNull();
        found!.AssetSymbol.Should().Be("TST");
    }

    [Fact]
    public void FindHolding_ReturnsNull_WhenNotFound()
    {
        var p     = EmptyPortfolio();
        var found = p.FindHolding(Guid.NewGuid());
        found.Should().BeNull();
    }

    [Fact]
    public void GetTotalValue_EqualsCashPlusHoldingsValue()
    {
        var p     = EmptyPortfolio(500m);
        var asset = MakeAsset(100m);
        p.AddOrUpdateHolding(_userId, asset, 3m, 80m);

        var allAssets = new List<Asset> { asset };
        p.GetTotalValue(allAssets).Should().Be(800m);
    }

    [Fact]
    public void GetTotalValue_EmptyHoldings_EqualsCashOnly()
    {
        var p = EmptyPortfolio(1234m);
        p.GetTotalValue([]).Should().Be(1234m);
    }

    [Fact]
    public void Holdings_ExposedAs_IReadOnlyList()
    {
        var p = EmptyPortfolio();
        p.Holdings.Should().BeAssignableTo<IReadOnlyList<UserAsset>>();
    }
}
