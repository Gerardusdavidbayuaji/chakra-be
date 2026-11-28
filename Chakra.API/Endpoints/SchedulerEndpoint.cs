using MediatR;
using Microsoft.AspNetCore.OpenApi;

using Chakra.Application.Common;
using Chakra.Application.Features.Scheduler;
using Chakra.Application.Features.Scheduler.Commands.RunDailyReminders;

namespace Chakra.API.Endpoints;

public static class SchedulerEndpoint
{
    // Hanya untuk uji coba jadwal pengingat di Development
    public static void MapSchedulerEndpoints(this IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup("daily-reminders")
            .WithTags("Scheduler (Development)")
            .RequireAuthorization()
            .WithOpenApi();

        group.MapPost("run", async (DateOnly? date, IMediator mediator) =>
            {
                var result = await mediator.Send(new RunDailyRemindersCommand(date));
                return result.ToHttpResult("Daily reminders executed");
            })
            .WithSummary("Run daily reminders for a date")
            .WithDescription("Development and admin only. Requires ?date=yyyy-MM-dd. Side effects are real (Snap transactions, Telegram messages).")
            .Produces<ApiResponse<DailyReminderResult>>();
    }
}
