using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MediatR;
using Chakra.Application.Features.Premium.Dtos;
using Chakra.Application.Mappers;
using Chakra.Application.Common;
using Chakra.Domain.Entities.Common;
using Chakra.Domain.Exceptions;

namespace Chakra.Application.Features.Premium.Commands.UpdatePremium;

internal sealed class UpdatePremiumCommandHandler : IRequestHandler<UpdatePremiumCommand, Result<PremiumResponseDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ILogger<UpdatePremiumCommandHandler> _logger;

    public UpdatePremiumCommandHandler(IApplicationDbContext context, ILogger<UpdatePremiumCommandHandler> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Result<PremiumResponseDto>> Handle(UpdatePremiumCommand request, CancellationToken cancellationToken)
    {
        var premiumId = new PremiumId(request.Id);

        var premium = await _context.Premiums
            .Include(p => p.Installments)
            .FirstOrDefaultAsync(p => p.Id == premiumId, cancellationToken);

        if (premium == null)
            return Result<PremiumResponseDto>.NotFound("Premium not found.");

        try
        {
            premium.Update(request.TotalAmount, request.TenorMonths, request.DueDayOfMonth,
                request.GracePeriodDays, request.StartDate);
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
        catch (DbUpdateException ex) when (ex is not DbUpdateConcurrencyException)
        {
            _logger.LogError(ex, "Failed to update premium {PremiumId}", request.Id);
            return Result<PremiumResponseDto>.Conflict("Premium cannot be changed because payment links have been created.");
        }

        return Result<PremiumResponseDto>.Success(premium.ToResponseDto());
    }
}
