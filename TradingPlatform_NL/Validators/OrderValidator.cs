using FluentValidation;

namespace TradingPlatform.Validators;

public class OrderValidator : AbstractValidator<OrderInput>
{
    public OrderValidator()
    {
        RuleFor(o => o.TriggerPrice)
            .GreaterThan(0).WithMessage("Trigger price must be greater than zero.");

        RuleFor(o => o.Quantity)
            .GreaterThan(0).WithMessage("Quantity must be greater than zero.");
    }
}
