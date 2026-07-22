namespace TradingPlatform.Tests.Models;

public class UserAssetTests
{
    private static UserAsset Make(decimal qty, decimal avgPrice) => new()
    {
        AssetId        = Guid.NewGuid(),
        AssetSymbol    = "BTC",
        AssetName      = "Bitcoin",
        AssetType      = AssetType.Crypto,
        Quantity       = qty,
        AverageBuyPrice = avgPrice
    };

    [Fact]
    public void MergeWith_AddsQuantity()
    {
        var ua = Make(2m, 100m);
        ua.MergeWith(3m, 120m);
        ua.Quantity.Should().Be(5m);
    }

    [Fact]
    public void MergeWith_RecalculatesWeightedAveragePrice()
    {
        var ua = Make(2m, 100m);
        ua.MergeWith(3m, 120m);
        ua.AverageBuyPrice.Should().BeApproximately(112m, 0.001m);
    }

    [Fact]
    public void MergeWith_SamePrice_AverageDoesNotChange()
    {
        var ua = Make(5m, 100m);
        ua.MergeWith(5m, 100m);
        ua.AverageBuyPrice.Should().Be(100m);
    }

    [Fact]
    public void Reduce_DecreasesQuantityByGivenAmount()
    {
        var ua = Make(10m, 50m);
        ua.Reduce(4m);
        ua.Quantity.Should().Be(6m);
    }

    [Fact]
    public void Reduce_FullQuantity_LeavesZero()
    {
        var ua = Make(5m, 100m);
        ua.Reduce(5m);
        ua.Quantity.Should().Be(0m);
    }

    [Fact]
    public void GetCurrentValue_ReturnsQuantityTimesCurrentPrice()
    {
        var ua = Make(4m, 100m);
        ua.GetCurrentValue(150m).Should().Be(600m);
    }

    [Fact]
    public void GetCostBasis_ReturnsQuantityTimesAveragePrice()
    {
        var ua = Make(4m, 100m);
        ua.GetCostBasis().Should().Be(400m);
    }

    [Fact]
    public void GetProfitLoss_Positive_WhenPriceRose()
    {
        var ua = Make(10m, 100m);
        ua.GetProfitLoss(150m).Should().Be(500m);
    }

    [Fact]
    public void GetProfitLoss_Negative_WhenPriceFell()
    {
        var ua = Make(10m, 100m);
        ua.GetProfitLoss(80m).Should().Be(-200m);
    }

    [Fact]
    public void GetProfitLossPercent_CalculatesCorrectPercentage()
    {
        var ua = Make(1m, 100m);
        ua.GetProfitLossPercent(125m).Should().BeApproximately(25m, 0.001m);
    }

    [Fact]
    public void GetProfitLossPercent_IsZero_WhenAveragePriceIsZero()
    {
        var ua = Make(1m, 0m);
        ua.GetProfitLossPercent(100m).Should().Be(0m);
    }
}
