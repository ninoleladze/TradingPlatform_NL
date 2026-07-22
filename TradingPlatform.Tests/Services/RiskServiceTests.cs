namespace TradingPlatform.Tests.Services;

public class RiskServiceTests
{
    private readonly RiskService _risk = new();
    private static readonly Guid _userId = Guid.NewGuid();

    private static Stock   Stock(decimal price)     => new() { Symbol = "S",   Name = "S",   AssetType = AssetType.Stock,     CurrentPrice = price, PreviousPrice = price };
    private static Crypto  Crypto(decimal price)    => new() { Symbol = "C",   Name = "C",   AssetType = AssetType.Crypto,    CurrentPrice = price, PreviousPrice = price };
    private static Bond    Bond(decimal price)      => new() { Symbol = "B",   Name = "B",   AssetType = AssetType.Bond,      CurrentPrice = price, PreviousPrice = price, MaturityDate = DateTime.UtcNow.AddYears(5) };
    private static Commodity Commodity(decimal price) => new() { Symbol = "CO", Name = "CO", AssetType = AssetType.Commodity, CurrentPrice = price, PreviousPrice = price };

    private static Portfolio EmptyPortfolio() => new() { UserId = _userId, CashBalance = 1_000m };

    private static Trader MakeUser() => new() { InitialBalance = 10_000m };

    [Fact]
    public void EmptyPortfolio_DiversificationIndex_IsZero()
    {
        var report = _risk.Analyze(MakeUser(), EmptyPortfolio(), []);
        report.DiversificationIndex.Should().Be(0m);
    }

    [Fact]
    public void EmptyPortfolio_IsNotHighRisk()
    {
        var report = _risk.Analyze(MakeUser(), EmptyPortfolio(), []);
        report.IsHighRisk.Should().BeFalse();
    }

    [Fact]
    public void OneAssetType_DiversificationIndex_IsOneQuarter()
    {
        var portfolio = EmptyPortfolio();
        var stock     = Stock(100m);
        portfolio.AddOrUpdateHolding(_userId, stock, 1m, 100m);

        var report = _risk.Analyze(MakeUser(), portfolio, [stock]);
        report.DiversificationIndex.Should().BeApproximately(0.25m, 0.001m);
    }

    [Fact]
    public void AllFourAssetTypes_DiversificationIndex_IsOne()
    {
        var portfolio = EmptyPortfolio();
        var s  = Stock(100m);
        var c  = Crypto(100m);
        var b  = Bond(100m);
        var co = Commodity(100m);

        portfolio.AddOrUpdateHolding(_userId, s,  1m, 100m);
        portfolio.AddOrUpdateHolding(_userId, c,  1m, 100m);
        portfolio.AddOrUpdateHolding(_userId, b,  1m, 100m);
        portfolio.AddOrUpdateHolding(_userId, co, 1m, 100m);

        var allAssets = new List<Asset> { s, c, b, co };
        var report    = _risk.Analyze(MakeUser(), portfolio, allAssets);
        report.DiversificationIndex.Should().Be(1m);
    }

    [Fact]
    public void SingleHoldingOver50Percent_IsHighRisk()
    {
        var portfolio = EmptyPortfolio();
        var stock     = Stock(1_000m);
        portfolio.AddOrUpdateHolding(_userId, stock, 1m, 1_000m);

        var portfolioHeavy = new Portfolio { UserId = _userId, CashBalance = 500m };
        portfolioHeavy.AddOrUpdateHolding(_userId, stock, 1m, 1_000m);

        var report = _risk.Analyze(MakeUser(), portfolioHeavy, [stock]);
        report.IsHighRisk.Should().BeTrue();
        report.ConcentrationExposure.Should().BeGreaterThan(0.5m);
    }

    [Fact]
    public void WellDiversifiedPortfolio_IsNotHighRisk()
    {
        var portfolio = EmptyPortfolio();
        var s  = Stock(100m);
        var c  = Crypto(100m);
        var b  = Bond(100m);

        portfolio.AddOrUpdateHolding(_userId, s, 3m, 100m);
        portfolio.AddOrUpdateHolding(_userId, c, 3m, 100m);
        portfolio.AddOrUpdateHolding(_userId, b, 3m, 100m);

        var report = _risk.Analyze(MakeUser(), portfolio, [s, c, b]);
        report.IsHighRisk.Should().BeFalse();
    }

    [Fact]
    public void TotalPortfolioValue_IsCalculatedCorrectly()
    {
        var portfolio = new Portfolio { UserId = _userId, CashBalance = 2_000m };
        var stock     = Stock(250m);
        portfolio.AddOrUpdateHolding(_userId, stock, 4m, 200m);

        var report = _risk.Analyze(MakeUser(), portfolio, [stock]);
        report.TotalPortfolioValue.Should().Be(3_000m);
        report.HoldingsValue.Should().Be(1_000m);
        report.CashBalance.Should().Be(2_000m);
    }

    [Fact]
    public void AllocationByType_GroupsHoldingsCorrectly()
    {
        var portfolio = EmptyPortfolio();
        var s1 = Stock(100m);
        var s2 = new Stock { Symbol = "S2", Name = "S2", AssetType = AssetType.Stock, CurrentPrice = 200m, PreviousPrice = 200m };
        var c  = Crypto(300m);

        portfolio.AddOrUpdateHolding(_userId, s1, 1m, 100m);
        portfolio.AddOrUpdateHolding(_userId, s2, 1m, 200m);
        portfolio.AddOrUpdateHolding(_userId, c,  1m, 300m);

        var report = _risk.Analyze(MakeUser(), portfolio, [s1, s2, c]);
        report.AllocationByType.Should().HaveCount(2);

        var stockAlloc  = report.AllocationByType.FirstOrDefault(a => a.AssetType == AssetType.Stock);
        var cryptoAlloc = report.AllocationByType.FirstOrDefault(a => a.AssetType == AssetType.Crypto);

        stockAlloc.Should().NotBeNull();
        stockAlloc!.Count.Should().Be(2);
        stockAlloc.TotalValue.Should().Be(300m);

        cryptoAlloc.Should().NotBeNull();
        cryptoAlloc!.Count.Should().Be(1);
        cryptoAlloc.TotalValue.Should().Be(300m);
    }
}
