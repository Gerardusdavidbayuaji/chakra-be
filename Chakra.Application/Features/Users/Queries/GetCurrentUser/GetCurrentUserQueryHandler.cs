using Chakra.Application.Common;
using Chakra.Application.Features.Users.Dtos;
using MediatR;

namespace Chakra.Application.Features.Users.Queries.GetCurrentUser;

internal sealed class GetCurrentUserQueryHandler : IRequestHandler<GetCurrentUserQuery, Result<CurrentUserResponseDto>>
{
    private readonly ICurrentUserService _currentUser;

    public GetCurrentUserQueryHandler(ICurrentUserService currentUser)
    {
        _currentUser = currentUser;
    }

    public Task<Result<CurrentUserResponseDto>> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        var user = _currentUser.GetCurrentUser();
        if (user is null)
            return Task.FromResult(Result<CurrentUserResponseDto>.Unauthorized("Unauthorized"));

        return Task.FromResult(Result<CurrentUserResponseDto>.Success(new CurrentUserResponseDto
        {
            Id = user.Id.Value,
            Name = user.Name,
            Email = user.Email,
            SupabaseAuthId = user.SupabaseAuthId,
            TelegramChatId = user.TelegramChatId,
            CreatedAt = user.CreatedAt
        }));
    }
}
