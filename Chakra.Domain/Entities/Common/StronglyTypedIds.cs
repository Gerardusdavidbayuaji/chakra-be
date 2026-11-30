namespace Chakra.Domain.Entities.Common;

public readonly record struct UserId(Guid Value)
{
    public static UserId New() => new(Guid.CreateVersion7());
    public override string ToString() => Value.ToString();
}

public readonly record struct PremiumId(Guid Value)
{
    public static PremiumId New() => new(Guid.CreateVersion7());
    public override string ToString() => Value.ToString();
}

public readonly record struct InstallmentId(Guid Value)
{
    public static InstallmentId New() => new(Guid.CreateVersion7());
    public override string ToString() => Value.ToString();
}

public readonly record struct OutboxMessageId(Guid Value)
{
    public static OutboxMessageId New() => new(Guid.CreateVersion7());
    public override string ToString() => Value.ToString();
}


public readonly record struct PaymentTransactionId(Guid Value)
{
    public static PaymentTransactionId New() => new(Guid.CreateVersion7());
    public override string ToString() => Value.ToString();
}

public readonly record struct JobRunId(Guid Value)
{
    public static JobRunId New() => new(Guid.CreateVersion7());
    public override string ToString() => Value.ToString();
}
