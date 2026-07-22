namespace TradingPlatform.Tests.Models;

public class InvestorTests
{
    private static Investor MakeInvestor(KycLevel kyc = KycLevel.Basic)
    {
        var inv = new Investor { InitialBalance = 10_000m };
        if (kyc != KycLevel.Basic) inv.UpgradeKyc(kyc);
        return inv;
    }

    [Fact]
    public void Constructor_SetsRole_ToInvestor()
    {
        MakeInvestor().Role.Should().Be(UserRole.Investor);
    }

    [Fact]
    public void GetWithdrawalLimit_Basic_Returns1000()
    {
        var inv = MakeInvestor(KycLevel.Basic);
        inv.GetWithdrawalLimit().Should().Be(1_000m);
    }

    [Fact]
    public void GetWithdrawalLimit_Standard_Returns10000()
    {
        var inv = MakeInvestor(KycLevel.Standard);
        inv.GetWithdrawalLimit().Should().Be(10_000m);
    }

    [Fact]
    public void GetWithdrawalLimit_Premium_ReturnsDecimalMax()
    {
        var inv = MakeInvestor(KycLevel.Premium);
        inv.GetWithdrawalLimit().Should().Be(decimal.MaxValue);
    }

    [Fact]
    public void SetStrategy_UpdatesAllThreeFields()
    {
        var inv = MakeInvestor();
        inv.SetStrategy(InvestmentStrategy.Aggressive, 20m, 24);
        inv.Strategy.Should().Be(InvestmentStrategy.Aggressive);
        inv.TargetAnnualReturn.Should().Be(20m);
        inv.InvestmentHorizonMonths.Should().Be(24);
    }

    [Fact]
    public void SetStrategy_DefaultStrategy_IsConservative()
    {
        MakeInvestor().Strategy.Should().Be(InvestmentStrategy.Conservative);
    }

    [Fact]
    public void EnableAutoRebalance_SetsToTrue()
    {
        var inv = MakeInvestor();
        inv.AutoRebalance.Should().BeFalse();
        inv.EnableAutoRebalance();
        inv.AutoRebalance.Should().BeTrue();
    }

    [Fact]
    public void DisableAutoRebalance_SetsToFalse()
    {
        var inv = MakeInvestor();
        inv.EnableAutoRebalance();
        inv.DisableAutoRebalance();
        inv.AutoRebalance.Should().BeFalse();
    }

    [Fact]
    public void UpgradeKyc_UpdatesKycLevel()
    {
        var inv = MakeInvestor(KycLevel.Basic);
        inv.UpgradeKyc(KycLevel.Premium);
        inv.KycLevel.Should().Be(KycLevel.Premium);
    }
}
