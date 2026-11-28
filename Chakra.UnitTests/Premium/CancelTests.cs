using Chakra.Domain.Entities.Enums;
using Chakra.Domain.Events;
using Chakra.Domain.Exceptions;
using Chakra.UnitTests.Support;

namespace Chakra.UnitTests.PremiumCancelTests;

public class CancelTests
{
    [Fact]
    public void Cancel_KeepsPaidAndCancelsOthers()
    {
        var premium = PremiumFactory.Create();
        premium.MarkInstallmentPaid(PremiumFactory.Nth(premium, 1).Id, PremiumFactory.Now);

        premium.Cancel();

        Assert.Equal(PremiumStatus.Cancelled, premium.Status);
        Assert.Equal(InstallmentStatus.Paid, PremiumFactory.Nth(premium, 1).Status);
        Assert.Equal(InstallmentStatus.Cancelled, PremiumFactory.Nth(premium, 2).Status);
        Assert.Equal(InstallmentStatus.Cancelled, PremiumFactory.Nth(premium, 3).Status);
    }

    [Fact]
    public void Cancel_Twice_Throws()
    {
        var premium = PremiumFactory.Create();
        premium.Cancel();

        var ex = Assert.Throws<DomainException>(() => premium.Cancel());

        Assert.Equal("Premium is already cancelled.", ex.Message);
    }

    [Fact]
    public void Cancel_Completed_Throws()
    {
        var premium = PremiumFactory.Create();
        PremiumFactory.PayAll(premium);

        var ex = Assert.Throws<DomainException>(() => premium.Cancel());

        Assert.Equal("Completed premium cannot be cancelled.", ex.Message);
    }

    [Fact]
    public void Cancel_RaisesPremiumCancelledEvent()
    {
        var premium = PremiumFactory.Create();

        premium.Cancel();

        var evt = Assert.Single(premium.DomainEvents.OfType<PremiumCancelledEvent>());
        Assert.Equal(premium.Id, evt.PremiumId);
    }
}
