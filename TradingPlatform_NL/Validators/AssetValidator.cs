using FluentValidation;

namespace TradingPlatform.Validators;

public class AssetValidator : AbstractValidator<AssetInput>
{
    public AssetValidator()
    {
        RuleFor(a => a.Symbol)
            .NotEmpty().WithMessage("Asset symbol is required.")
            .MaximumLength(10).WithMessage("Symbol cannot exceed 10 characters.")
            .Matches("^[A-Z0-9]+$").WithMessage("Symbol must be uppercase letters and numbers only.");

        RuleFor(a => a.Name)
            .NotEmpty().WithMessage("Asset name is required.")
            .MaximumLength(100).WithMessage("Asset name cannot exceed 100 characters.");

        RuleFor(a => a.Price)
            .GreaterThan(0).WithMessage("Price must be greater than zero.");

        RuleFor(a => a.Description)
            .MaximumLength(500).WithMessage("Description cannot exceed 500 characters.");
    }
}
