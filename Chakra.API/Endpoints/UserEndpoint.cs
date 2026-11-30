using MediatR;
using Microsoft.AspNetCore.OpenApi;

using Chakra.Application.Common;
using Chakra.Application.Features.Users.Dtos;
using Chakra.Application.Features.Users.Queries.GetCurrentUser;
using Chakra.Application.Features.Users.Queries.GetUsers;

namespace Chakra.API.Endpoints;

public static class UserEndpoint
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup("users")
            .WithTags("Users")
            .RequireAuthorization()
            .WithOpenApi();

        group.MapGet("", async (IMediator mediator, [AsParameters] GetUsersQuery query) =>
            {
                var result = await mediator.Send(query);
                return result.ToHttpResult("Data retrieved successfully");
            })
            .WithSummary("List users")
            .WithDescription("Admin only.")
            .Produces<ApiResponse<PaginatedResult<UserResponseDto>>>();

        group.MapGet("me", async (IMediator mediator) =>
            {
                var result = await mediator.Send(new GetCurrentUserQuery());
                return result.ToHttpResult("Data retrieved successfully");
            })
            .WithSummary("Get the signed-in user")
            .Produces<ApiResponse<CurrentUserResponseDto>>();
    }
}
