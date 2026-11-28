using Microsoft.EntityFrameworkCore;
using Gridify;
using Mapster;
using MediatR;
using Chakra.Application.Features.Premium.Dtos;
using Chakra.Application.Common;

namespace Chakra.Application.Features.Premium.Queries.GetAllPremium;

internal sealed class GetAllPremiumQueryHandler : IRequestHandler<GetAllPremiumQuery, Result<PaginatedResult<PremiumResponseDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetAllPremiumQueryHandler(IApplicationDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<PaginatedResult<PremiumResponseDto>>> Handle(GetAllPremiumQuery request, CancellationToken cancellationToken)
    {
        var gridifyQuery = request.ToGridifyQuery();

        // Cicilan dimuat agar ringkasan (PaidInstallmentCount, RemainingAmount, NextDueDate) terisi
        var query = _context.Premiums
            .AsNoTracking()
            .Include(p => p.Installments)
            .AsQueryable();

        if (!_currentUser.IsAdmin)
        {
            // Non-null: AuthorizationBehavior sudah menolak request tanpa login
            var userId = _currentUser.DatabaseUserId!.Value;
            query = query.Where(p => p.UserId == userId);
        }

        query = query.ApplyFilteringAndOrdering(gridifyQuery);

        var count = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((gridifyQuery.Page - 1) * gridifyQuery.PageSize)
            .Take(gridifyQuery.PageSize)
            .ToListAsync(cancellationToken);

        var data = items.Adapt<IEnumerable<PremiumResponseDto>>()!;

        return Result<PaginatedResult<PremiumResponseDto>>.Success(new PaginatedResult<PremiumResponseDto>
        {
            Data = data,
            Count = count,
            Page = gridifyQuery.Page,
            PageSize = gridifyQuery.PageSize,
            TotalPages = (int)Math.Ceiling(count / (double)gridifyQuery.PageSize)
        });
    }
}
