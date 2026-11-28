using Chakra.Application.Features.Premium.Dtos;
using Chakra.Application.Common;

namespace Chakra.Application.Features.Premium.Queries.GetPremiumById;

public record GetPremiumByIdQuery(Guid Id) : IAuthorizedRequest<Result<PremiumResponseDto>>;
