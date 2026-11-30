namespace Chakra.Domain.Entities.Enums;

public enum PaymentRejectionReason
{
    PremiumNotActive,
    InstallmentNotFound,
    InstallmentAlreadyPaid,
    PreviousInstallmentUnpaid,
    AmountMismatch
}
