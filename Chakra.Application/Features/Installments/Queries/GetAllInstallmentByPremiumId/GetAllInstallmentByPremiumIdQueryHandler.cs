using Microsoft.EntityFrameworkCore;
using Gridify;
using Mapster;
using MediatR;
using Chakra.Application.Common;
using Chakra.Application.Features.Installments.Dtos;
using Chakra.Domain.Entities.Common;

namespace Chakra.Application.Features.Installments.Queries.GetAllInstallmentByPremiumId;

internal sealed class GetAllInstallmentByPremiumIdQueryHandler
    : IRequestHandler<GetAllInstallmentByPremiumIdQuery, Result<PaginatedResult<InstallmentResponseDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetAllInstallmentByPremiumIdQueryHandler(IApplicationDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<PaginatedResult<InstallmentResponseDto>>> Handle(
        GetAllInstallmentByPremiumIdQuery request, CancellationToken cancellationToken)
    {
        // Dijamin terisi oleh validator
        var premiumId = new PremiumId(request.PremiumId!.Value);
        var isAdmin = _currentUser.IsAdmin;
        var userId = _currentUser.DatabaseUserId!.Value;

        // Premium milik orang lain dijawab sama dengan tidak ada
        var premiumVisible = await _context.Premiums
            .AnyAsync(p => p.Id == premiumId && (isAdmin || p.UserId == userId), cancellationToken);
        if (!premiumVisible)
            return Result<PaginatedResult<InstallmentResponseDto>>.NotFound("Premium not found.");

        var gridifyQuery = request.ToGridifyQuery();

        var query = _context.Installments
            .AsNoTracking()
            .Where(i => i.PremiumId == premiumId)
            .ApplyFilteringAndOrdering(gridifyQuery);

        var count = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((gridifyQuery.Page - 1) * gridifyQuery.PageSize)
            .Take(gridifyQuery.PageSize)
            .ToListAsync(cancellationToken);

        var data = items.Adapt<IEnumerable<InstallmentResponseDto>>()!;

        return Result<PaginatedResult<InstallmentResponseDto>>.Success(new PaginatedResult<InstallmentResponseDto>
        {
            Data = data,
            Count = count,
            Page = gridifyQuery.Page,
            PageSize = gridifyQuery.PageSize,
            TotalPages = (int)Math.Ceiling(count / (double)gridifyQuery.PageSize)
        });
    }
}
