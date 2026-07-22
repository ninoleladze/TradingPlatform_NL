namespace TradingPlatform.Tests.Models;

public class UserDomainTests
{
    private static Trader MakeUser() => new() { InitialBalance = 10_000m };

    [Fact]
    public void SetCredentials_SetsAllThreeFields()
    {
        var u = MakeUser();
        u.SetCredentials("nino", "nino@test.ge", "hashed");
        u.Username.Should().Be("nino");
        u.Email.Should().Be("nino@test.ge");
        u.PasswordHash.Should().Be("hashed");
    }

    [Fact]
    public void UpdatePasswordHash_ChangesHash()
    {
        var u = MakeUser();
        u.SetCredentials("x", "x@x.com", "old");
        u.UpdatePasswordHash("new-hash");
        u.PasswordHash.Should().Be("new-hash");
    }

    [Fact]
    public void AssignPortfolio_SetsPortfolioId()
    {
        var u  = MakeUser();
        var id = Guid.NewGuid();
        u.AssignPortfolio(id);
        u.PortfolioId.Should().Be(id);
    }

    [Fact]
    public void PromoteToVip_SetsIsVipToTrue()
    {
        var u = MakeUser();
        u.IsVip.Should().BeFalse();
        u.PromoteToVip();
        u.IsVip.Should().BeTrue();
    }

    [Fact]
    public void Ban_SetsIsBannedToTrue()
    {
        var u = MakeUser();
        u.IsBanned.Should().BeFalse();
        u.Ban();
        u.IsBanned.Should().BeTrue();
    }

    [Fact]
    public void Unban_SetsIsBannedToFalse()
    {
        var u = MakeUser();
        u.Ban();
        u.Unban();
        u.IsBanned.Should().BeFalse();
    }

    [Fact]
    public void UpgradeKyc_ChangesKycLevel()
    {
        var u = MakeUser();
        u.KycLevel.Should().Be(KycLevel.Basic);
        u.UpgradeKyc(KycLevel.Premium);
        u.KycLevel.Should().Be(KycLevel.Premium);
    }

    [Fact]
    public void Admin_RecordAction_AppendsToHistory()
    {
        var a = new Admin();
        a.RecordAction("Added asset BTC");
        a.ActionHistory.Should().HaveCount(1);
        a.ActionHistory[0].Should().Contain("Added asset BTC");
    }

    [Fact]
    public void Admin_IncrementAssetsManaged_IncreasesByOne()
    {
        var a = new Admin();
        a.IncrementAssetsManaged();
        a.IncrementAssetsManaged();
        a.AssetsManaged.Should().Be(2);
    }

    [Fact]
    public void Admin_IncrementNewsPublished_IncreasesByOne()
    {
        var a = new Admin();
        a.IncrementNewsPublished();
        a.NewsPublished.Should().Be(1);
    }
}
