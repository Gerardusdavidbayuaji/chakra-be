using MediatR;
using Microsoft.AspNetCore.OpenApi;

using Chakra.Application.Common;
using Chakra.Application.Features.Installments.Commands.PayInstallment;
using Chakra.Application.Features.Installments.Dtos;
using Chakra.Application.Features.Installments.Queries.GetAllInstallmentByPremiumId;
using Chakra.Application.Features.Installments.Queries.GetInstallmentById;
using Chakra.Application.Features.Payments.Commands.CreatePaymentLink;
using Chakra.Application.Features.Payments.Dtos;

namespace Chakra.API.Endpoints;

public static class InstallmentEndpoint
{
    public static void MapInstallmentEndpoints(this IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup("installments")
            .WithTags("Installments")
            .RequireAuthorization()
            .WithOpenApi();

        // Cicilan punya identitas sendiri, jadi top-level + filter ?premiumId= (rest-api-design §3)
        group.MapGet("", async (IMediator mediator, [AsParameters] GetAllInstallmentByPremiumIdQuery query) =>
            {
                var result = await mediator.Send(query);
                return result.ToHttpResult("Data retrieved successfully");
            })
            .WithSummary("List installments of a premium")
            .WithDescription("Requires ?premiumId=. A regular user only sees installments of their own premium.")
            .Produces<ApiResponse<PaginatedResult<InstallmentResponseDto>>>();

        group.MapGet("{id:guid}", async (Guid id, IMediator mediator) =>
            {
                var result = await mediator.Send(new GetInstallmentByIdQuery(id));
                return result.ToHttpResult("Data retrieved successfully");
            })
            .WithSummary("Get an installment")
            .Produces<ApiResponse<InstallmentResponseDto>>();

        group.MapPost("{id:guid}/pay", async (Guid id, IMediator mediator) =>
            {
                var result = await mediator.Send(new PayInstallmentCommand(id));
                return result.ToHttpResult("Installment paid successfully");
            })
            .WithSummary("Mark an installment as paid")
            .WithDescription("Admin only. Manual payment; installments must be paid in order.")
            .Produces<ApiResponse<InstallmentResponseDto>>();

        // Singleton sub-resource: satu link aktif per cicilan, dipakai ulang bila masih berlaku
        group.MapPost("{id:guid}/payment-link", async (Guid id, IMediator mediator) =>
            {
                var result = await mediator.Send(new CreatePaymentLinkCommand(id));
                return result.ToHttpResult("Payment link created successfully");
            })
            .WithSummary("Create or reuse a payment link")
            .WithDescription("Owner or admin. Returns the existing Midtrans link while it is still valid.")
            .Produces<ApiResponse<PaymentLinkDto>>();
    }
}
