using Chakra.Application.Common;
using Chakra.Application.Features.Payments.Dtos;

namespace Chakra.Application.Features.Payments.Commands.AllocatePayment;

public record AllocatePaymentCommand(Guid PaymentId, string? Note) : IAdminRequest<Result<PaymentTransactionDto>>;
