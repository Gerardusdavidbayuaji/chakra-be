using Microsoft.EntityFrameworkCore;
using MediatR;
using Chakra.Application.Features.Premium.Dtos;
using Chakra.Application.Common;
using Chakra.Application.Mappers;
using Chakra.Domain.Entities.Common;
using Chakra.Domain.Exceptions;

namespace Chakra.Application.Features.Premium.Commands.ResumeReminders;

internal sealed class ResumeRemindersCommandHandler : IRequestHandler<ResumeRemindersCommand, Result<PremiumResponseDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public ResumeRemindersCommandHandler(IApplicationDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<PremiumResponseDto>> Handle(ResumeRemindersCommand request, CancellationToken cancellationToken)
    {
        var premiumId = new PremiumId(request.PremiumId);

        var premium = await _context.Premiums
            .Include(p => p.Installments)
            .FirstOrDefaultAsync(p => p.Id == premiumId, cancellationToken);

        if (premium == null)
            return Result<PremiumResponseDto>.NotFound("Premium not found.");

        if (_currentUser.DatabaseUserId == null)
            return Result<PremiumResponseDto>.Unauthorized("Unauthorized");

        try
        {
            premium.ResumeReminders();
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
