using Chakra.Application.Features.Premium.Dtos;
using Chakra.Domain.Entities;
using Mapster;

namespace Chakra.Application.Mappers;

public static class PremiumMappers
{
    public static PremiumResponseDto ToResponseDto(this Premium premium) =>
        premium.Adapt<PremiumResponseDto>()!;
}