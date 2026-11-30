using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;

using Chakra.Application.Common;
using Chakra.Application.Features.Outbox.Commands.EnqueueTestOutboxMessage;

namespace Chakra.API.Endpoints;

public static class OutboxEndpoint
{
    // Hanya untuk uji coba worker di Development
    public static void MapOutboxEndpoints(this IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup("outbox-messages")
            .WithTags("Outbox (Development)")
            .RequireAuthorization()
            .WithOpenApi();

        group.MapPost("", async ([FromBody] EnqueueTestOutboxMessageCommand command, IMediator mediator) =>
            {
                var result = await mediator.Send(command);
                return result.ToAcceptedHttpResult("Outbox message enqueued");
            })
            .WithSummary("Enqueue a test outbox message")
            .WithDescription("Development only. Queues a Telegram message for the outbox worker; returns the message id.")
            .Produces<ApiResponse<Guid>>(StatusCodes.Status202Accepted);
    }
}
