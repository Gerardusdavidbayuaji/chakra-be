using MediatR;
using Microsoft.AspNetCore.OpenApi;

using Chakra.Application.Common;
using Chakra.Application.Features.Midtrans.Commands.ProcessMidtransNotification;
using Chakra.Application.Features.Midtrans.Dtos;

namespace Chakra.API.Endpoints;

public static class MidtransEndpoint
{
    public static void MapMidtransEndpoints(this IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup("webhooks")
            .WithTags("Midtrans")
            .WithOpenApi();

        // Dipanggil server Midtrans (anonymous). Keaslian dicek lewat signature_key di handler;
        // notifikasi berulang diproses idempoten berdasarkan order_id.
        group.MapPost("midtrans", async (MidtransNotificationDto notification, IMediator mediator) =>
            {
                var result = await mediator.Send(new ProcessMidtransNotificationCommand(notification));
                return result.ToHttpResult("Notification processed");
            })
            .AllowAnonymous()
            .WithSummary("Midtrans payment notification webhook")
            .WithDescription("Called by Midtrans. Verified with signature_key; repeated notifications are ignored.")
            .Produces<ApiResponse<string>>();
    }
}
