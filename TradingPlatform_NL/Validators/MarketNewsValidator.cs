using FluentValidation;

namespace TradingPlatform.Validators;

public class MarketNewsValidator : AbstractValidator<MarketNewsInput>
{
    public MarketNewsValidator()
    {
        RuleFor(n => n.Title)
            .NotEmpty().WithMessage("News title is required.")
            .MaximumLength(150).WithMessage("Title cannot exceed 150 characters.");

        RuleFor(n => n.Description)
            .NotEmpty().WithMessage("News description is required.")
            .MaximumLength(1000).WithMessage("Description cannot exceed 1000 characters.");

        RuleFor(n => n.ImpactPercent)
            .InclusiveBetween(-100m, 100m).WithMessage("Impact must be between -100% and +100%.");

        RuleFor(n => n.AffectedAssetSymbol)
            .NotEmpty().WithMessage("Affected asset symbol is required.");
    }
}
