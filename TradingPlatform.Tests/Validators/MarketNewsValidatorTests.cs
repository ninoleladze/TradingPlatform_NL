namespace TradingPlatform.Tests.Validators;

public class MarketNewsValidatorTests
{
    private readonly MarketNewsValidator _validator = new();

    private static MarketNewsInput Valid() => new()
    {
        Title               = "Fed raises interest rates",
        Description         = "The Federal Reserve raised rates by 25bps, impacting bond markets.",
        ImpactPercent       = -3.5m,
        AffectedAssetSymbol = "US10Y"
    };

    [Fact]
    public void ValidInput_PassesValidation()
    {
        _validator.Validate(Valid()).IsValid.Should().BeTrue();
    }

    [Fact]
    public void EmptyTitle_FailsValidation()
    {
        var i = Valid(); i.Title = "";
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void TitleOver150Chars_FailsValidation()
    {
        var i = Valid(); i.Title = new string('A', 151);
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void EmptyDescription_FailsValidation()
    {
        var i = Valid(); i.Description = "";
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void DescriptionOver1000Chars_FailsValidation()
    {
        var i = Valid(); i.Description = new string('x', 1001);
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(-100)]
    [InlineData(0)]
    [InlineData(100)]
    [InlineData(50.5)]
    [InlineData(-33.3)]
    public void ImpactWithinRange_PassesValidation(double impact)
    {
        var i = Valid(); i.ImpactPercent = (decimal)impact;
        _validator.Validate(i).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(-100.01)]
    [InlineData(100.01)]
    [InlineData(-999)]
    [InlineData(999)]
    public void ImpactOutsideRange_FailsValidation(double impact)
    {
        var i = Valid(); i.ImpactPercent = (decimal)impact;
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void EmptyAssetSymbol_FailsValidation()
    {
        var i = Valid(); i.AffectedAssetSymbol = "";
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void ValidAssetSymbol_PassesValidation()
    {
        var i = Valid(); i.AffectedAssetSymbol = "BTC";
        _validator.Validate(i).IsValid.Should().BeTrue();
    }
}
