using Chakra.Application.Features.Premium.Dtos;
using Chakra.Application.Common;

namespace Chakra.Application.Features.Premium.Commands.CancelPremium;

public record CancelPremiumCommand(Guid Id) : IAdminRequest<Result<PremiumResponseDto>>;
