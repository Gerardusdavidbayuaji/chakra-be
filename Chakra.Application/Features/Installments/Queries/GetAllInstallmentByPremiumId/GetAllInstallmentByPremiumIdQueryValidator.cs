using FluentValidation;

namespace Chakra.Application.Features.Installments.Queries.GetAllInstallmentByPremiumId;

public sealed class GetAllInstallmentByPremiumIdQueryValidator : AbstractValidator<GetAllInstallmentByPremiumIdQuery>
{
    public GetAllInstallmentByPremiumIdQueryValidator()
    {
        RuleFor(x => x.PremiumId)
            .NotEmpty().WithMessage("Query parameter 'premiumId' is required.");
    }
}
