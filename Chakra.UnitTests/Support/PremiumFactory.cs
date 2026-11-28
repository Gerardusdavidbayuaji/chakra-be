using Chakra.Domain.Entities;
using Chakra.Domain.Entities.Common;

namespace Chakra.UnitTests.Support;

internal static class PremiumFactory
{
    public static readonly DateTime Now = new(2027, 1, 10, 2, 0, 0, DateTimeKind.Utc);

    // Default: 3 cicilan x 4.000.000, jatuh tempo 15 Jan / 15 Feb / 15 Mar 2027, grace 7 hari
    public static Premium Create(decimal total = 12_000_000m, int tenorMonths = 3, int dueDayOfMonth = 15,
        int grace = 7, DateOnly? start = null) =>
        Premium.Create(UserId.New(), total, tenorMonths, dueDayOfMonth, grace, start ?? new DateOnly(2027, 1, 10));

    public static void PayAll(Premium premium)
    {
        foreach (var installment in premium.Installments.OrderBy(i => i.InstallmentNumber).ToList())
            premium.MarkInstallmentPaid(installment.Id, Now);
    }

    public static Installment Nth(Premium premium, int number) =>
        premium.Installments.Single(i => i.InstallmentNumber == number);
}
