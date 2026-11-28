using Microsoft.EntityFrameworkCore;
using MediatR;
using Chakra.Application.Features.Premium.Dtos;
using Chakra.Application.Common;
using Chakra.Application.Mappers;
using Chakra.Domain.Entities.Common;
using Chakra.Domain.Exceptions;

namespace Chakra.Application.Features.Premium.Commands.PauseReminders;

internal sealed class PauseRemindersCommandHandler : IRequestHandler<PauseRemindersCommand, Result<PremiumResponseDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly TimeProvider _timeProvider;

    public PauseRemindersCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        TimeProvider timeProvider)
    {
        _context = context;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<Result<PremiumResponseDto>> Handle(PauseRemindersCommand request, CancellationToken cancellationToken)
    {
        var premiumId = new PremiumId(request.PremiumId);

        var premium = await _context.Premiums
            .Include(p => p.Installments)
            .FirstOrDefaultAsync(p => p.Id == premiumId, cancellationToken);

        if (premium == null)
            return Result<PremiumResponseDto>.NotFound("Premium not found.");

        var adminId = _currentUser.DatabaseUserId;
        if (adminId == null)
            return Result<PremiumResponseDto>.Unauthorized("Unauthorized");

        try
        {
            premium.PauseReminders(adminId.Value, _timeProvider.GetUtcNow().UtcDateTime);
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
