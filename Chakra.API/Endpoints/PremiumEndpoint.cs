using MediatR;
using Microsoft.AspNetCore.OpenApi;

using Chakra.Application.Common;
using Chakra.Application.Features.Premium.Commands.CancelPremium;
using Chakra.Application.Features.Premium.Commands.CreatePremium;
using Chakra.Application.Features.Premium.Commands.PauseReminders;
using Chakra.Application.Features.Premium.Commands.ResumeReminders;
using Chakra.Application.Features.Premium.Commands.UpdatePremium;
using Chakra.Application.Features.Premium.Dtos;
using Chakra.Application.Features.Premium.Queries.GetAllPremium;
using Chakra.Application.Features.Premium.Queries.GetPremiumById;

namespace Chakra.API.Endpoints;

public static class PremiumEndpoint
{
    public static void MapPremiumEndpoints(this IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup("premiums")
            .WithTags("Premiums")
            .RequireAuthorization()
            .WithOpenApi();

        group.MapGet("", async (IMediator mediator, [AsParameters] GetAllPremiumQuery query) =>
            {
                var result = await mediator.Send(query);
                return result.ToHttpResult("Data retrieved successfully");
            })
            .WithSummary("List premiums")
            .WithDescription("Admin sees all premiums; a regular user only sees their own.")
            .Produces<ApiResponse<PaginatedResult<PremiumResponseDto>>>();

        group.MapGet("{id:guid}", async (Guid id, IMediator mediator) =>
            {
                var result = await mediator.Send(new GetPremiumByIdQuery(id));
                return result.ToHttpResult("Data retrieved successfully");
            })
            .WithSummary("Get a premium")
            .Produces<ApiResponse<PremiumResponseDto>>();

        group.MapPost("", async (CreatePremiumRequestDto dto, IMediator mediator) =>
            {
                var result = await mediator.Send(new CreatePremiumCommand
                {
                    UserId = dto.UserId,
                    TotalAmount = dto.TotalAmount,
                    TenorMonths = dto.TenorMonths,
                    DueDayOfMonth = dto.DueDayOfMonth,
                    GracePeriodDays = dto.GracePeriodDays,
                    StartDate = dto.StartDate
                });
                return result.ToCreatedHttpResult(p => $"/api/v1/premiums/{p.Id}");
            })
            .WithSummary("Create a premium")
            .WithDescription("Admin only. Generates the installment schedule from the tenor and due day.")
            .Produces<ApiResponse<PremiumResponseDto>>(StatusCodes.Status201Created);

        group.MapPut("{id:guid}", async (Guid id, UpdatePremiumRequestDto dto, IMediator mediator) =>
            {
                var result = await mediator.Send(new UpdatePremiumCommand
                {
                    Id = id,
                    TotalAmount = dto.TotalAmount,
                    TenorMonths = dto.TenorMonths,
                    DueDayOfMonth = dto.DueDayOfMonth,
                    GracePeriodDays = dto.GracePeriodDays,
                    StartDate = dto.StartDate
                });
                return result.ToHttpResult("Data updated successfully");
            })
            .WithSummary("Update a premium")
            .WithDescription("Admin only. Rejected with 409 once payment links have been created.")
            .Produces<ApiResponse<PremiumResponseDto>>();

        group.MapPost("{id:guid}/cancel", async (Guid id, IMediator mediator) =>
            {
                var result = await mediator.Send(new CancelPremiumCommand(id));
                return result.ToHttpResult("Premium cancelled successfully");
            })
            .WithSummary("Cancel a premium")
            .WithDescription("Admin only. Pending payment links are expired in the background.")
            .Produces<ApiResponse<PremiumResponseDto>>();

        group.MapPost("{id:guid}/reminders/pause", async (Guid id, IMediator mediator) =>
            {
                var result = await mediator.Send(new PauseRemindersCommand(id));
                return result.ToHttpResult("Reminders paused successfully");
            })
            .WithSummary("Pause premium reminders")
            .WithDescription("Admin only. Stops Telegram reminders for this premium until resumed.")
            .Produces<ApiResponse<PremiumResponseDto>>();

        group.MapPost("{id:guid}/reminders/resume", async (Guid id, IMediator mediator) =>
            {
                var result = await mediator.Send(new ResumeRemindersCommand(id));
                return result.ToHttpResult("Reminders resumed successfully");
            })
            .WithSummary("Resume premium reminders")
            .WithDescription("Admin only.")
            .Produces<ApiResponse<PremiumResponseDto>>();
    }
}
