using Chakra.Domain.Entities.Common;
using Chakra.Domain.Entities.Enums;
using Chakra.Domain.Events;
using Chakra.Domain.Exceptions;
using Chakra.UnitTests.Support;

namespace Chakra.UnitTests.PremiumPaymentTests;

public class PaymentTests
{
    private static readonly DateTime Now = PremiumFactory.Now;

    [Fact]
    public void Pay_SecondBeforeFirst_Throws()
    {
        var premium = PremiumFactory.Create();

        var ex = Assert.Throws<DomainException>(() =>
            premium.MarkInstallmentPaid(PremiumFactory.Nth(premium, 2).Id, Now));

        Assert.Equal("Previous installments must be paid first.", ex.Message);
    }

    [Fact]
    public void Pay_FirstTwiceManually_Throws()
    {
        var premium = PremiumFactory.Create();
        var first = PremiumFactory.Nth(premium, 1);
        premium.MarkInstallmentPaid(first.Id, Now);

        var ex = Assert.Throws<DomainException>(() => premium.MarkInstallmentPaid(first.Id, Now));

        Assert.Equal("Installment is already paid.", ex.Message);
    }

    [Fact]
    public void Pay_SameMidtransOrderTwice_IsIdempotent()
    {
        var premium = PremiumFactory.Create();
        var first = PremiumFactory.Nth(premium, 1);
        var one = premium.MarkInstallmentPaid(first.Id, Now, "CHK-1");
        var eventsAfterFirst = premium.DomainEvents.Count;

        var two = premium.MarkInstallmentPaid(first.Id, Now.AddMinutes(5), "CHK-1");

        Assert.Same(one, two);
        Assert.Equal(1, eventsAfterFirst);
        Assert.Equal(eventsAfterFirst, premium.DomainEvents.Count);
    }

    [Fact]
    public void Pay_DifferentMidtransOrderOnPaidInstallment_Throws()
    {
        var premium = PremiumFactory.Create();
        var first = PremiumFactory.Nth(premium, 1);
        premium.MarkInstallmentPaid(first.Id, Now, "CHK-1");

        var ex = Assert.Throws<DomainException>(() => premium.MarkInstallmentPaid(first.Id, Now, "CHK-2"));

        Assert.Equal("Installment is already paid.", ex.Message);
    }

    [Fact]
    public void Pay_All_CompletesPremium()
    {
        var premium = PremiumFactory.Create();

        PremiumFactory.PayAll(premium);

        Assert.Equal(PremiumStatus.Completed, premium.Status);
        Assert.Equal(0m, premium.RemainingAmount);
        Assert.Null(premium.NextDueDate);
        Assert.Equal(3, premium.PaidInstallmentCount);
    }

    [Fact]
    public void Pay_RaisesEvent_PremiumCompletedOnlyOnLast()
    {
        var premium = PremiumFactory.Create();

        PremiumFactory.PayAll(premium);

        var events = premium.DomainEvents.OfType<InstallmentPaidEvent>().ToList();
        Assert.Equal(3, events.Count);
        Assert.False(events[0].PremiumCompleted);
        Assert.False(events[1].PremiumCompleted);
        Assert.True(events[2].PremiumCompleted);
        Assert.Equal(3, events[2].InstallmentNumber);
        Assert.Equal(premium.Id, events[2].PremiumId);
    }

    [Fact]
    public void Pay_CancelledPremium_Throws()
    {
        var premium = PremiumFactory.Create();
        var first = PremiumFactory.Nth(premium, 1);
        premium.Cancel();

        var ex = Assert.Throws<DomainException>(() => premium.MarkInstallmentPaid(first.Id, Now));

        Assert.Equal("Premium is not active.", ex.Message);
    }

    [Fact]
    public void Pay_UnknownInstallment_Throws()
    {
        var premium = PremiumFactory.Create();

        var ex = Assert.Throws<DomainException>(() => premium.MarkInstallmentPaid(InstallmentId.New(), Now));

        Assert.Equal("Installment not found in this premium.", ex.Message);
    }

    [Fact]
    public void CheckCanPay_ReturnsEachRejectionReason()
    {
        var active = PremiumFactory.Create();
        var first = PremiumFactory.Nth(active, 1);
        var second = PremiumFactory.Nth(active, 2);

        Assert.Null(active.GetPaymentRejectionReason(first.Id));
        Assert.Equal(PaymentRejectionReason.PreviousInstallmentUnpaid, active.GetPaymentRejectionReason(second.Id));
        Assert.Equal(PaymentRejectionReason.InstallmentNotFound, active.GetPaymentRejectionReason(InstallmentId.New()));

        active.MarkInstallmentPaid(first.Id, Now);
        Assert.Equal(PaymentRejectionReason.InstallmentAlreadyPaid, active.GetPaymentRejectionReason(first.Id));
        Assert.Null(active.GetPaymentRejectionReason(second.Id));

        var cancelled = PremiumFactory.Create();
        var id = PremiumFactory.Nth(cancelled, 1).Id;
        cancelled.Cancel();
        Assert.Equal(PaymentRejectionReason.PremiumNotActive, cancelled.GetPaymentRejectionReason(id));
    }

    [Fact]
    public void NextUnpaidInstallment_FollowsPayments()
    {
        var premium = PremiumFactory.Create();
        Assert.Equal(1, premium.NextUnpaidInstallment()!.InstallmentNumber);

        premium.MarkInstallmentPaid(PremiumFactory.Nth(premium, 1).Id, Now);
        Assert.Equal(2, premium.NextUnpaidInstallment()!.InstallmentNumber);

        premium.MarkInstallmentPaid(PremiumFactory.Nth(premium, 2).Id, Now);
        premium.MarkInstallmentPaid(PremiumFactory.Nth(premium, 3).Id, Now);
        Assert.Null(premium.NextUnpaidInstallment());
    }

    [Fact]
    public void NextUnpaidInstallment_CancelledPremium_IsNull()
    {
        var premium = PremiumFactory.Create();
        premium.Cancel();

        Assert.Null(premium.NextUnpaidInstallment());
    }
}
