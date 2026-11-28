using Chakra.Domain.Entities.Common;
using Chakra.Domain.Entities.Enums;
using Chakra.Domain.Entities.Reminders;
using Chakra.Domain.Events;
using Chakra.Domain.Exceptions;

namespace Chakra.Domain.Entities;

public class Premium : Aggregate<PremiumId>
{
    private readonly List<Installment> _installments = new();

    public UserId UserId { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal BaseInstallmentAmount { get; private set; }
    public int TenorMonths { get; private set; }
    public int DueDayOfMonth { get; private set; }
    public int GracePeriodDays { get; private set; }
    public DateOnly StartDate { get; private set; }
    public PremiumStatus Status { get; private set; }

    public bool RemindersPaused { get; private set; }
    public DateTime? RemindersPausedAt { get; private set; }
    public UserId? RemindersPausedByUserId { get; private set; }

    public User User { get; private set; } = null!;
    public IReadOnlyCollection<Installment> Installments => _installments.AsReadOnly();

    public int PaidInstallmentCount => _installments.Count(i => i.Status == InstallmentStatus.Paid);
    public decimal RemainingAmount => OutstandingInstallments().Sum(i => i.Amount);
    public DateOnly? NextDueDate => OutstandingInstallments().OrderBy(i => i.DueDate).FirstOrDefault()?.DueDate;

    private Premium()
    {
    }

    public static Premium Create(UserId userId, decimal totalAmount, int tenorMonths, int dueDayOfMonth,
        int gracePeriodDays, DateOnly startDate)
    {
        var premium = new Premium
        {
            Id = PremiumId.New(),
            UserId = userId,
            Status = PremiumStatus.Active
        };

        premium.ApplyTerms(totalAmount, tenorMonths, dueDayOfMonth, gracePeriodDays, startDate);
        return premium;
    }

    public void Update(decimal totalAmount, int tenorMonths, int dueDayOfMonth, int gracePeriodDays, DateOnly startDate)
    {
        if (Status != PremiumStatus.Active)
            throw new DomainException("Only active premium can be changed.");

        if (_installments.Any(i => i.Status == InstallmentStatus.Paid))
            throw new DomainException("Premium cannot be changed because installments have already been paid.");

        ApplyTerms(totalAmount, tenorMonths, dueDayOfMonth, gracePeriodDays, startDate);
    }

    public void Cancel()
    {
        if (Status == PremiumStatus.Cancelled)
            throw new DomainException("Premium is already cancelled.");

        if (Status == PremiumStatus.Completed)
            throw new DomainException("Completed premium cannot be cancelled.");

        Status = PremiumStatus.Cancelled;

        foreach (var installment in _installments.Where(i => i.Status != InstallmentStatus.Paid))
            installment.Cancel();

        AddDomainEvent(new PremiumCancelledEvent(Id));
    }

    public Installment MarkInstallmentPaid(InstallmentId installmentId, DateTime paidAt, string? paymentOrderId = null)
    {
        var installment = _installments.FirstOrDefault(i => i.Id == installmentId);

        if (installment is { Status: InstallmentStatus.Paid }
            && paymentOrderId != null
            && paymentOrderId == installment.PaymentOrderId)
            return installment;

        var rejection = GetPaymentRejectionReason(installmentId);
        if (rejection != null)
            throw new DomainException(rejection.Value switch
            {
                PaymentRejectionReason.PremiumNotActive => "Premium is not active.",
                PaymentRejectionReason.InstallmentNotFound => "Installment not found in this premium.",
                PaymentRejectionReason.InstallmentAlreadyPaid => "Installment is already paid.",
                PaymentRejectionReason.PreviousInstallmentUnpaid => "Previous installments must be paid first.",
                _ => "Installment cannot be paid."
            });

        installment!.MarkPaid(paidAt, paymentOrderId);

        if (_installments.All(i => i.Status == InstallmentStatus.Paid))
            Status = PremiumStatus.Completed;

        AddDomainEvent(new InstallmentPaidEvent(
            installment.Id, Id, UserId, installment.InstallmentNumber, installment.Amount,
            Status == PremiumStatus.Completed, paymentOrderId));

        return installment;
    }

    public PaymentRejectionReason? GetPaymentRejectionReason(InstallmentId installmentId)
    {
        if (Status != PremiumStatus.Active)
            return PaymentRejectionReason.PremiumNotActive;

        var installment = _installments.FirstOrDefault(i => i.Id == installmentId);
        if (installment == null)
            return PaymentRejectionReason.InstallmentNotFound;

        if (installment.Status == InstallmentStatus.Paid)
            return PaymentRejectionReason.InstallmentAlreadyPaid;

        if (_installments.Any(i => i.InstallmentNumber < installment.InstallmentNumber
                                   && i.Status != InstallmentStatus.Paid))
            return PaymentRejectionReason.PreviousInstallmentUnpaid;

        return null;
    }

    public Installment? NextUnpaidInstallment() =>
        OutstandingInstallments().OrderBy(i => i.InstallmentNumber).FirstOrDefault();

    public void PauseReminders(UserId adminId, DateTime now)
    {
        if (Status != PremiumStatus.Active)
            throw new DomainException("Only active premium can pause reminders.");

        if (RemindersPaused)
            throw new DomainException("Reminders are already paused.");

        RemindersPaused = true;
        RemindersPausedAt = now;
        RemindersPausedByUserId = adminId;
    }

    public void ResumeReminders()
    {
        if (!RemindersPaused)
            throw new DomainException("Reminders are not paused.");

        RemindersPaused = false;
        RemindersPausedAt = null;
        RemindersPausedByUserId = null;
    }

    public ReminderDecision ProcessDailyReminders(DateOnly today, ReminderPolicy policy)
    {
        if (Status != PremiumStatus.Active)
            return ReminderDecision.None;

        foreach (var installment in OutstandingInstallments().ToList())
        {
            if (today > installment.DueDate.AddDays(GracePeriodDays))
                installment.PromoteTo(InstallmentStatus.Overdue);
        }

        var target = NextUnpaidInstallment();
        if (target == null)
            return ReminderDecision.None;

        var dueDate = target.DueDate;

        if (today >= dueDate.AddDays(-policy.DaysBeforeFirst))
            target.PromoteTo(InstallmentStatus.Reminder1);

        if (today >= dueDate.AddDays(-policy.DaysBeforeSecond))
            target.PromoteTo(InstallmentStatus.Reminder2);

        var gracePeriodEndsOn = dueDate.AddDays(GracePeriodDays);
        var daysLate = Math.Max(0, today.DayNumber - dueDate.DayNumber);

        if (RemindersPaused)
            return new ReminderDecision(target, null, daysLate, gracePeriodEndsOn, false);

        var adminAlertDue = today >= dueDate.AddDays(policy.AdminAlertAfterDueDays)
                            && target.OverdueAlertSentOn == null;

        var slot = LatestReminderSlot(dueDate, today, policy);
        ReminderKind? kind = slot != null && (target.LastRemindedOn == null || target.LastRemindedOn < slot)
            ? ReminderKindFor(today, dueDate, GracePeriodDays, policy)
            : null;

        return new ReminderDecision(target, kind, daysLate, gracePeriodEndsOn, adminAlertDue);
    }

    public void RecordReminderSent(InstallmentId installmentId, DateOnly today) =>
        FindInstallment(installmentId).RecordReminder(today);

    public void RecordOverdueAlertSent(InstallmentId installmentId, DateOnly today) =>
        FindInstallment(installmentId).RecordOverdueAlert(today);

    private Installment FindInstallment(InstallmentId installmentId) =>
        _installments.FirstOrDefault(i => i.Id == installmentId)
        ?? throw new DomainException("Installment not found in this premium.");

    private static DateOnly? LatestReminderSlot(DateOnly dueDate, DateOnly today, ReminderPolicy policy)
    {
        if (today < dueDate.AddDays(-policy.DaysBeforeFirst))
            return null;

        if (today < dueDate.AddDays(-policy.DaysBeforeSecond))
            return dueDate.AddDays(-policy.DaysBeforeFirst);

        if (today < dueDate)
            return dueDate.AddDays(-policy.DaysBeforeSecond);

        if (policy.RepeatEveryDays <= 0)
            return dueDate;

        var cycles = (today.DayNumber - dueDate.DayNumber) / policy.RepeatEveryDays;
        return dueDate.AddDays(cycles * policy.RepeatEveryDays);
    }

    private static ReminderKind ReminderKindFor(DateOnly today, DateOnly dueDate, int gracePeriodDays, ReminderPolicy policy)
    {
        if (today < dueDate.AddDays(-policy.DaysBeforeSecond))
            return ReminderKind.Upcoming;

        if (today < dueDate)
            return ReminderKind.DueTomorrow;

        if (today == dueDate)
            return ReminderKind.DueToday;

        if (today <= dueDate.AddDays(gracePeriodDays))
            return ReminderKind.GracePeriod;

        return ReminderKind.Overdue;
    }

    private void ApplyTerms(decimal totalAmount, int tenorMonths, int dueDayOfMonth, int gracePeriodDays, DateOnly startDate)
    {
        if (tenorMonths <= 0)
            throw new DomainException("TenorMonths must be greater than zero.");

        if (dueDayOfMonth is < 1 or > 31)
            throw new DomainException("DueDayOfMonth must be between 1 and 31.");

        if (gracePeriodDays < 0)
            throw new DomainException("GracePeriodDays must not be negative.");

        if (totalAmount % 1 != 0)
            throw new DomainException("Total amount must be a whole rupiah amount.");

        if (totalAmount < tenorMonths)
            throw new DomainException("Total amount must be at least equal to tenorMonths.");

        TotalAmount = totalAmount;
        TenorMonths = tenorMonths;
        DueDayOfMonth = dueDayOfMonth;
        GracePeriodDays = gracePeriodDays;
        StartDate = startDate;
        BaseInstallmentAmount = Math.Floor(totalAmount / tenorMonths);

        GenerateSchedule();
    }

    private void GenerateSchedule()
    {
        _installments.Clear();

        var firstDue = DueDateIn(StartDate.Year, StartDate.Month);
        var firstDueMonth = firstDue < StartDate ? StartDate.AddMonths(1) : StartDate;

        for (var i = 1; i <= TenorMonths; i++)
        {
            var month = new DateOnly(firstDueMonth.Year, firstDueMonth.Month, 1).AddMonths(i - 1);
            var amount = i == TenorMonths ? TotalAmount - BaseInstallmentAmount * (TenorMonths - 1) : BaseInstallmentAmount;
            _installments.Add(Installment.Create(Id, i, DueDateIn(month.Year, month.Month), amount));
        }
    }

    private DateOnly DueDateIn(int year, int month) =>
        new(year, month, Math.Min(DueDayOfMonth, DateTime.DaysInMonth(year, month)));

    private IEnumerable<Installment> OutstandingInstallments() =>
        _installments.Where(i => i.Status is not (InstallmentStatus.Paid or InstallmentStatus.Cancelled));
}
