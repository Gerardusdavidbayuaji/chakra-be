using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;

using Chakra.Application.Common;
using Chakra.Application.Features.Telegram.Commands.CreateTelegramLink;
using Chakra.Application.Features.Telegram.Commands.ProcessTelegramWebhook;
using Chakra.Application.Features.Telegram.Dtos;

namespace Chakra.API.Endpoints;

public static class TelegramEndpoint
{
    public static void MapTelegramEndpoints(this IEndpointRouteBuilder builder)
    {
        var links = builder.MapGroup("telegram-links")
            .WithTags("Telegram")
            .RequireAuthorization()
            .WithOpenApi();

        links.MapPost("", async (IMediator mediator) =>
            {
                var result = await mediator.Send(new CreateTelegramLinkCommand());
                return result.ToHttpResult("Telegram link created successfully");
            })
            .WithSummary("Create a Telegram link")
            .WithDescription("Returns a one-time deep link that connects the signed-in user to the Telegram bot.")
            .Produces<ApiResponse<TelegramLinkResponseDto>>();

        var webhooks = builder.MapGroup("webhooks")
            .WithTags("Telegram")
            .WithOpenApi();

        // Dipanggil server Telegram. Secret dikirim lewat header, bukan query string (rest-api-design §13).
        // Selalu 200 untuk secret valid agar Telegram tidak mengirim ulang.
        webhooks.MapPost("telegram", async (
                [FromHeader(Name = "X-Telegram-Bot-Api-Secret-Token")] string? secretToken,
                TelegramUpdateDto update,
                IMediator mediator) =>
            {
                var result = await mediator.Send(new ProcessTelegramWebhookCommand(secretToken, update));
                return result.ToHttpResult("Update processed");
            })
            .AllowAnonymous()
            .WithSummary("Telegram bot webhook")
            .WithDescription("Called by Telegram. Authenticated with the X-Telegram-Bot-Api-Secret-Token header.")
            .Produces<ApiResponse<string>>();
    }
}
