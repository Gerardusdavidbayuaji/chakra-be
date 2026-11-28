using Microsoft.EntityFrameworkCore;
using MediatR;
using Chakra.Application.Features.Premium.Dtos;
using Chakra.Application.Common;
using Chakra.Application.Mappers;
using Chakra.Domain.Entities.Common;
using Chakra.Domain.Exceptions;

namespace Chakra.Application.Features.Premium.Commands.CancelPremium;

internal sealed class CancelPremiumCommandHandler : IRequestHandler<CancelPremiumCommand, Result<PremiumResponseDto>>
{
    private readonly IApplicationDbContext _context;

    public CancelPremiumCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Result<PremiumResponseDto>> Handle(CancelPremiumCommand request, CancellationToken cancellationToken)
    {
        var premiumId = new PremiumId(request.Id);

        var premium = await _context.Premiums
            .Include(p => p.Installments)
            .FirstOrDefaultAsync(p => p.Id == premiumId, cancellationToken);

        if (premium == null)
            return Result<PremiumResponseDto>.NotFound("Premium not found.");

        try
        {
            premium.Cancel();
        }
        catch (DomainException ex)
        {
            return Result<PremiumResponseDto>.Failure(ex.Message);
        }

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<PremiumResponseDto>.Conflict("Premium was modified by another request, please retry.");
        }

        return Result<PremiumResponseDto>.Success(premium.ToResponseDto());
    }
}
