namespace TradingPlatform.Tests.Validators;

public class AssetValidatorTests
{
    private readonly AssetValidator _validator = new();

    private static AssetInput Valid() => new()
    {
        Symbol      = "AAPL",
        Name        = "Apple Inc.",
        Price       = 195.50m,
        Description = "Consumer electronics."
    };

    [Fact]
    public void ValidInput_PassesValidation()
    {
        _validator.Validate(Valid()).IsValid.Should().BeTrue();
    }

    [Fact]
    public void EmptySymbol_FailsValidation()
    {
        var i = Valid(); i.Symbol = "";
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void LowercaseSymbol_FailsValidation()
    {
        var i = Valid(); i.Symbol = "aapl";
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void SymbolTooLong_FailsValidation()
    {
        var i = Valid(); i.Symbol = "TOOLONGSYM";
        _validator.Validate(i).IsValid.Should().BeTrue();
        i.Symbol = "TOOLONGSYM1";
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void SymbolWithNumbers_PassesValidation()
    {
        var i = Valid(); i.Symbol = "BTC2";
        _validator.Validate(i).IsValid.Should().BeTrue();
    }

    [Fact]
    public void EmptyName_FailsValidation()
    {
        var i = Valid(); i.Name = "";
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void NameExceeds100Chars_FailsValidation()
    {
        var i = Valid(); i.Name = new string('A', 101);
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void PriceZero_FailsValidation()
    {
        var i = Valid(); i.Price = 0m;
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void NegativePrice_FailsValidation()
    {
        var i = Valid(); i.Price = -10m;
        _validator.Validate(i).IsValid.Should().BeFalse();
    }

    [Fact]
    public void SmallPositivePrice_PassesValidation()
    {
        var i = Valid(); i.Price = 0.0001m;
        _validator.Validate(i).IsValid.Should().BeTrue();
    }

    [Fact]
    public void EmptyDescription_PassesValidation()
    {
        var i = Valid(); i.Description = "";
        _validator.Validate(i).IsValid.Should().BeTrue();
    }

    [Fact]
    public void DescriptionOver500Chars_FailsValidation()
    {
        var i = Valid(); i.Description = new string('x', 501);
        _validator.Validate(i).IsValid.Should().BeFalse();
    }
}
