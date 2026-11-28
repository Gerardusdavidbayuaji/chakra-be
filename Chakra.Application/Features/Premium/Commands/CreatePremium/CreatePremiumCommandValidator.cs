using FluentValidation;

namespace Chakra.Application.Features.Premium.Commands.CreatePremium;

public sealed class CreatePremiumCommandValidator : AbstractValidator<CreatePremiumCommand>
{
    public CreatePremiumCommandValidator()
    {
            RuleFor(x => x.UserId)
                .NotEmpty().WithMessage("userId is required");

            RuleFor(x => x.TotalAmount)
                .GreaterThan(0).WithMessage("Total  amount must be greater than zero")
                .Must(x => x % 1 == 0).WithMessage("Total amount must be a whole rupiah amount");

            RuleFor(x => x)
                .Must(x => x.TotalAmount >= x.TenorMonths).WithMessage("Total amount must be at least equal to tenorMonths")
                .OverridePropertyName(nameof(CreatePremiumCommand.TotalAmount));

            RuleFor(x => x.TenorMonths)
                .GreaterThan(0).WithMessage("TenorMonths must be greater than zero");

            RuleFor(x => x.DueDayOfMonth)
                .InclusiveBetween(1, 31).WithMessage("DueDayOfMonth  must be between 1 and 31");

            RuleFor(x => x.GracePeriodDays)
                .GreaterThanOrEqualTo(0).WithMessage("GracePeriodDays must be greater than or equal to 0");

            RuleFor(x => x.StartDate)
                .NotEmpty().WithMessage("StartDate  is required");
    }
}
