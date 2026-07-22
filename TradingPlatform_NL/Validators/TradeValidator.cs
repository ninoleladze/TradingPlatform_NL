using FluentValidation;

namespace TradingPlatform.Validators;

public class TradeValidator : AbstractValidator<TradeInput>
{
    public TradeValidator()
    {
        RuleFor(t => t.AssetSymbol)
            .NotEmpty().WithMessage("Asset symbol is required.");

        RuleFor(t => t.Quantity)
            .GreaterThan(0).WithMessage("Quantity must be greater than zero.")
            .LessThanOrEqualTo(1_000_000).WithMessage("Quantity exceeds maximum allowed per trade.");

        RuleFor(t => t.AssetExists)
            .Equal(true).WithMessage("Asset not found in the market.");
    }
}
