using Chakra.Domain.Entities.Common;

namespace Chakra.Domain.Events;

public sealed record InstallmentPaidEvent(
    InstallmentId InstallmentId,
    PremiumId PremiumId,
    UserId UserId,
    int InstallmentNumber,
    decimal Amount,
    bool PremiumCompleted,
    string? PaymentOrderId) : IDomainEvent;
