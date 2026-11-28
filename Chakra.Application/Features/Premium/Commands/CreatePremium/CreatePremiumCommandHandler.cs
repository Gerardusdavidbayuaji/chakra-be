using Microsoft.EntityFrameworkCore;
using MediatR;
using PremiumEntity = Chakra.Domain.Entities.Premium;
using Chakra.Application.Features.Premium.Dtos;
using Chakra.Application.Mappers;
using Chakra.Application.Common;
using Chakra.Domain.Entities.Common;
using Chakra.Domain.Exceptions;

namespace Chakra.Application.Features.Premium.Commands.CreatePremium;

internal sealed class CreatePremiumCommandHandler : IRequestHandler<CreatePremiumCommand, Result<PremiumResponseDto>>
{
    private readonly IApplicationDbContext _context;

    public CreatePremiumCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Result<PremiumResponseDto>> Handle(CreatePremiumCommand request, CancellationToken cancellationToken)
    {
            var userId = new UserId(request.UserId);

            var userExists = await _context.Users.AnyAsync(u => u.Id == userId, cancellationToken);
            if (!userExists)
                return Result<PremiumResponseDto>.NotFound("User not found");

            PremiumEntity premium;
            try
            {
                premium = PremiumEntity.Create(userId, request.TotalAmount, request.TenorMonths, request.DueDayOfMonth,
                    request.GracePeriodDays, request.StartDate);
            }
            catch (DomainException ex)
            {
                return Result<PremiumResponseDto>.Failure(ex.Message);
            }

            _context.Premiums.Add(premium);
            await _context.SaveChangesAsync(cancellationToken);

            return Result<PremiumResponseDto>.Success(premium.ToResponseDto());
    }
}
