using FluentValidation;
using TradingCardCommerce.Application.Commands;

namespace TradingCardCommerce.Application.Validators;

/// <summary>
/// Validator for CreateListingCommand.
/// </summary>
public class CreateListingCommandValidator : AbstractValidator<CreateListingCommand>
{
    public CreateListingCommandValidator()
    {
        RuleFor(x => x.SellerId)
            .NotEmpty().WithMessage("Seller ID is required");

        RuleFor(x => x.TradingCardId)
            .NotEmpty().WithMessage("Trading card ID is required");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Price must be greater than 0")
            .LessThanOrEqualTo(1000000).WithMessage("Price cannot exceed 1,000,000");

        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage("Currency is required")
            .Length(3).WithMessage("Currency must be a 3-letter code (e.g., USD)");

        RuleFor(x => x.Condition)
            .NotEmpty().WithMessage("Condition is required")
            .MaximumLength(50).WithMessage("Condition cannot exceed 50 characters");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Quantity must be greater than 0")
            .LessThanOrEqualTo(1000).WithMessage("Quantity cannot exceed 1000");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description cannot exceed 1000 characters");
    }
}

