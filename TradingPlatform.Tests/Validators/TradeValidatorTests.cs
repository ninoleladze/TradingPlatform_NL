namespace TradingPlatform.Tests.Validators;

public class TradeValidatorTests
{
    private readonly TradeValidator _validator = new();

    private static TradeInput Valid() => new()
    {
        AssetSymbol = "BTC",
        Quantity    = 0.5m,
        AssetExists = true
    };

    [Fact]
    public void ValidInput_PassesValidation()
    {
        _validator.Validate(Valid()).IsValid.Should().BeTrue();
    }

    [Fact]
    public void EmptySymbol_FailsValidation()
    {
        var i = Valid(); i.AssetSymbol = "";
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void ZeroQuantity_FailsValidation()
    {
        var i = Valid(); i.Quantity = 0m;
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void NegativeQuantity_FailsValidation()
    {
        var i = Valid(); i.Quantity = -1m;
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void QuantityExceedsMaximum_FailsValidation()
    {
        var i = Valid(); i.Quantity = 1_000_001m;
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void SmallFractionalQuantity_PassesValidation()
    {
        var i = Valid(); i.Quantity = 0.0001m;
        _validator.Validate(i).IsValid.Should().BeTrue();
    }

    [Fact]
    public void AssetNotFound_FailsValidation()
    {
        var i = Valid(); i.AssetExists = false;
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void AssetNotFound_ErrorMessage_MentionsAsset()
    {
        var i = Valid(); i.AssetExists = false;
        var result = _validator.Validate(i);
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("not found"));
    }
}
