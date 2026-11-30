using MediatR;
using Microsoft.AspNetCore.OpenApi;

using Chakra.Application.Common;
using Chakra.Application.Features.Payments.Commands.AllocatePayment;
using Chakra.Application.Features.Payments.Commands.RefundPayment;
using Chakra.Application.Features.Payments.Dtos;
using Chakra.Application.Features.Payments.Queries.GetUnappliedPayments;

namespace Chakra.API.Endpoints;

public static class PaymentEndpoint
{
    public static void MapPaymentEndpoints(this IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup("payments")
            .WithTags("Payments")
            .RequireAuthorization()
            .WithOpenApi();

        group.MapGet("unapplied", async (IMediator mediator, [AsParameters] GetUnappliedPaymentsQuery query) =>
            {
                var result = await mediator.Send(query);
                return result.ToHttpResult("Data retrieved successfully");
            })
            .WithSummary("List unapplied payments")
            .WithDescription("Admin only. Payments received that could not be applied to an installment automatically.")
            .Produces<ApiResponse<PaginatedResult<UnappliedPaymentDto>>>();

        group.MapPost("{id:guid}/allocate", async (Guid id, AllocatePaymentRequestDto? body, IMediator mediator) =>
            {
                var result = await mediator.Send(new AllocatePaymentCommand(id, body?.Note));
                return result.ToHttpResult("Payment allocated successfully");
            })
            .WithSummary("Allocate an unapplied payment")
            .WithDescription("Admin only. Applies the payment to the next unpaid installment; 409 if it is no longer unapplied.")
            .Produces<ApiResponse<PaymentTransactionDto>>();

        group.MapPost("{id:guid}/refund", async (Guid id, RefundPaymentRequestDto body, IMediator mediator) =>
            {
                var result = await mediator.Send(new RefundPaymentCommand(id, body.Reference, body.Note));
                return result.ToHttpResult("Payment refunded successfully");
            })
            .WithSummary("Refund an unapplied payment")
            .WithDescription("Admin only. Records a manual refund with its transfer reference.")
            .Produces<ApiResponse<PaymentTransactionDto>>();
    }
}
