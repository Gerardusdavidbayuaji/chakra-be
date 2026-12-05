using Chakra.Application.Common;
using Chakra.Application.Features.Installments.Dtos;

namespace Chakra.Application.Features.Installments.Queries.GetAllInstallmentByPremiumId;

public class GetAllInstallmentByPremiumIdQuery : PaginatedRequest, IAuthorizedRequest<Result<PaginatedResult<InstallmentResponseDto>>>
{
    public Guid? PremiumId { get; set; }
}
