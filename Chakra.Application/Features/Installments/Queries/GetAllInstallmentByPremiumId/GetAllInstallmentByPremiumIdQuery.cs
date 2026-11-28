using Chakra.Application.Common;
using Chakra.Application.Features.Installments.Dtos;

namespace Chakra.Application.Features.Installments.Queries.GetAllInstallmentByPremiumId;

public class GetAllInstallmentByPremiumIdQuery : PaginatedRequest, IAuthorizedRequest<Result<PaginatedResult<InstallmentResponseDto>>>
{
    // Nullable agar ?premiumId= yang kosong ditolak validator (400 ber-envelope), bukan oleh binding
    public Guid? PremiumId { get; set; }
}
