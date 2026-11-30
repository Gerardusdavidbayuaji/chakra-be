using Chakra.Application.Common;
using Chakra.Application.Features.Users.Dtos;

namespace Chakra.Application.Features.Users.Queries.GetCurrentUser;

public sealed record GetCurrentUserQuery : IAuthorizedRequest<Result<CurrentUserResponseDto>>;
