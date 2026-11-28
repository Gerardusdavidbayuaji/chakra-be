using Chakra.Application.Features.Premium.Dtos;
using Chakra.Application.Common;

namespace Chakra.Application.Features.Premium.Queries.GetAllPremium;

public class GetAllPremiumQuery : PaginatedRequest, IAuthorizedRequest<Result<PaginatedResult<PremiumResponseDto>>>;
