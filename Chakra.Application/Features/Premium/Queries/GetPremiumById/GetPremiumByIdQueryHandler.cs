using Microsoft.EntityFrameworkCore;
using MediatR;
using Chakra.Application.Features.Premium.Dtos;
using Chakra.Application.Common;
using Chakra.Application.Mappers;
using Chakra.Domain.Entities.Common;

namespace Chakra.Application.Features.Premium.Queries.GetPremiumById;

internal sealed class GetPremiumByIdQueryHandler : IRequestHandler<GetPremiumByIdQuery, Result<PremiumResponseDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetPremiumByIdQueryHandler(IApplicationDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<PremiumResponseDto>> Handle(GetPremiumByIdQuery request, CancellationToken cancellationToken)
    {
        var premiumId = new PremiumId(request.Id);

        var premium = await _context.Premiums
            .AsNoTracking()
            .Include(p => p.Installments)
            .FirstOrDefaultAsync(p => p.Id == premiumId, cancellationToken);

        // Premium milik orang lain dijawab sama dengan tidak ada, agar keberadaannya tidak bocor
        if (premium == null || (!_currentUser.IsAdmin && premium.UserId != _currentUser.DatabaseUserId))
            return Result<PremiumResponseDto>.NotFound("Premium not found.");

        // PaidInstallmentCount, RemainingAmount, NextDueDate diisi Mapster dari properti ringkasan Premium
        return Result<PremiumResponseDto>.Success(premium.ToResponseDto());
    }
}
