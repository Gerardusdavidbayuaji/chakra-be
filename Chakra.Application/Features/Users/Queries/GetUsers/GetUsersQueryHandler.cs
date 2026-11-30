using Chakra.Application.Common;
using Chakra.Application.Features.Users.Dtos;
using Gridify;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Chakra.Application.Features.Users.Queries.GetUsers;

internal sealed class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, Result<PaginatedResult<UserResponseDto>>>
{
    private readonly IApplicationDbContext _context;

    public GetUsersQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Result<PaginatedResult<UserResponseDto>>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        var gridifyQuery = request.ToGridifyQuery();

        var query = _context.Users
            .AsNoTracking()
            .ApplyFilteringAndOrdering(gridifyQuery);

        var count = await query.CountAsync(cancellationToken);

        var users = await query
            .Skip((gridifyQuery.Page - 1) * gridifyQuery.PageSize)
            .Take(gridifyQuery.PageSize)
            .ToListAsync(cancellationToken);

        // Mapping di memori karena EF tidak bisa menerjemahkan .Value pada kolom ber-converter
        var data = users
            .Select(u => new UserResponseDto
            {
                Id = u.Id.Value,
                Name = u.Name,
                Email = u.Email,
                TelegramChatId = u.TelegramChatId,
                CreatedAt = u.CreatedAt
            })
            .ToList();

        return Result<PaginatedResult<UserResponseDto>>.Success(new PaginatedResult<UserResponseDto>
        {
            Data = data,
            Count = count,
            Page = gridifyQuery.Page,
            PageSize = gridifyQuery.PageSize,
            TotalPages = (int)Math.Ceiling(count / (double)gridifyQuery.PageSize)
        });
    }
}
