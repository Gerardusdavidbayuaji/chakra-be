using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Chakra.Application.Common;
using Chakra.Application.Features.Scheduler.Settings;
using Chakra.Application.Services;
using Chakra.Domain.Entities;
using Chakra.Domain.Entities.Common;
using Chakra.Domain.Entities.Enums;
using Chakra.Domain.Entities.Reminders;

namespace Chakra.Application.Features.Scheduler;

public sealed record DailyReminderResult(
    int PremiumsProcessed, int RemindersQueued, int AdminAlertsQueued, int Skipped, int Failures);

// Dipanggil worker (dan nanti pemicu lain). Satu scope DI + DbContext per premium
public class DailyReminderService
{
    private readonly IApplicationDbContext _context;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SchedulerSettings _settings;
    private readonly ILogger<DailyReminderService> _logger;

    public DailyReminderService(
        IApplicationDbContext context,
        IServiceScopeFactory scopeFactory,
        IOptions<SchedulerSettings> settings,
        ILogger<DailyReminderService> logger)
    {
        _context = context;
        _scopeFactory = scopeFactory;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<DailyReminderResult> RunAsync(DateOnly businessDate, CancellationToken cancellationToken)
    {
        var policy = _settings.ToPolicy();
        var premiumIds = await GetCandidateIdsAsync(businessDate, policy.DaysBeforeFirst, cancellationToken);

        var processed = 0;
        var remindersQueued = 0;
        var alertsQueued = 0;
        var skipped = 0;
        var failures = 0;

        foreach (var premiumId in premiumIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            processed++;

            var outcome = await ProcessPremiumAsync(premiumId, businessDate, policy, cancellationToken);
            remindersQueued += outcome.RemindersQueued;
            alertsQueued += outcome.AdminAlertsQueued;
            skipped += outcome.Skipped;
            failures += outcome.Failures;
        }

        _logger.LogInformation(
            "Daily reminders for {BusinessDate}: processed {Processed}, reminders {Reminders}, admin alerts {Alerts}, skipped {Skipped}, failures {Failures}",
            businessDate, processed, remindersQueued, alertsQueued, skipped, failures);

        return new DailyReminderResult(processed, remindersQueued, alertsQueued, skipped, failures);
    }

    // Id kandidat dibaca halaman demi halaman (offset paging, BatchSize per halaman, urut Id) sebelum pemrosesan dimulai,
    // sehingga premium yang berubah selama pemrosesan tidak menggeser halaman
    private async Task<List<PremiumId>> GetCandidateIdsAsync(
        DateOnly businessDate, int daysBeforeFirst, CancellationToken cancellationToken)
    {
        var cutoff = businessDate.AddDays(daysBeforeFirst);
        var batchSize = Math.Max(1, _settings.BatchSize);
        var ids = new List<PremiumId>();

        while (true)
        {
            var page = await _context.Premiums
                .AsNoTracking()
                .Where(p => p.Status == PremiumStatus.Active
                            && p.Installments.Any(i => i.Status != InstallmentStatus.Paid
                                                       && i.Status != InstallmentStatus.Cancelled
                                                       && i.DueDate <= cutoff))
                .OrderBy(p => p.Id)
                .Skip(ids.Count)
                .Take(batchSize)
                .Select(p => p.Id)
                .ToListAsync(cancellationToken);

            ids.AddRange(page);

            if (page.Count < batchSize)
                return ids;
        }
    }

    private readonly record struct PremiumOutcome(int RemindersQueued, int AdminAlertsQueued, int Skipped, int Failures);

    private async Task<PremiumOutcome> ProcessPremiumAsync(
        PremiumId premiumId, DateOnly businessDate, ReminderPolicy policy,
        CancellationToken cancellationToken)
    {
        var remindersQueued = 0;
        var alertsQueued = 0;
        var skipped = 0;
        var failures = 0;

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
            var paymentLinks = scope.ServiceProvider.GetRequiredService<IPaymentLinkService>();

            var premium = await context.Premiums
                .Include(p => p.Installments)
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.Id == premiumId, cancellationToken);

            if (premium == null)
                return new PremiumOutcome(0, 0, 0, 0);

            var decision = premium.ProcessDailyReminders(businessDate, policy);
            var target = decision.Target;

            if (decision.Kind != null && target != null)
            {
                if (premium.User.TelegramChatId == null)
                {
                    _logger.LogInformation(
                        "Premium {PremiumId}: user has no linked Telegram, reminder skipped", premiumId);
                    skipped++;
                }
                else if (!await IsStillPayableAsync(context, premium.Id, target.Id, cancellationToken))
                {
                    // Dibayar/dibatalkan di tengah run: tidak ada link dan tidak ada pesan
                    _logger.LogWarning(
                        "Premium {PremiumId}: installment {InstallmentId} is no longer payable, reminder skipped",
                        premiumId, target.Id);
                    skipped++;
                }
                else
                {
                    var link = await paymentLinks.GetOrCreateAsync(target.Id, cancellationToken);

                    if (link.IsSuccess && link.Data != null)
                    {
                        var text = ReminderMessages.ForCustomer(decision, link.Data.RedirectUrl, businessDate);
                        context.OutboxMessages.Add(
                            OutboxMessage.CreateTelegram(OutboxMessageType.TelegramReminder, premium.UserId, text));
                        premium.RecordReminderSent(target.Id, businessDate);
                        remindersQueued++;
                    }
                    else if (link.ErrorType == ErrorType.Unavailable)
                    {
                        _logger.LogWarning(
                            "Premium {PremiumId}: payment link unavailable ({Error}), will retry", premiumId, link.Error);
                        failures++;
                    }
                    else
                    {
                        _logger.LogWarning(
                            "Premium {PremiumId}: payment link not created ({Error}), reminder skipped",
                            premiumId, link.Error);
                        skipped++;
                    }
                }
            }

            if (decision.AdminAlertDue && target != null)
            {
                var admins = await context.Users
                    .Where(u => u.Role == UserRole.Admin && u.TelegramChatId != null)
                    .ToListAsync(cancellationToken);

                if (admins.Count == 0)
                {
                    _logger.LogWarning(
                        "Premium {PremiumId}: overdue alert due but no admin has linked Telegram", premiumId);
                }
                else
                {
                    var text = ReminderMessages.ForAdmin(premium.User, target);
                    foreach (var admin in admins)
                        context.OutboxMessages.Add(
                            OutboxMessage.CreateTelegram(OutboxMessageType.AdminAlert, admin.Id, text));

                    premium.RecordOverdueAlertSent(target.Id, businessDate);
                    alertsQueued++;
                }
            }

            // Selalu disimpan agar perubahan status tersimpan walau tidak ada pesan
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Premium {PremiumId}: concurrent change detected, will be re-evaluated", premiumId);
            return new PremiumOutcome(0, 0, 0, 1);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Premium {PremiumId}: failed to process reminders", premiumId);
            return new PremiumOutcome(0, 0, 0, 1);
        }

        return new PremiumOutcome(remindersQueued, alertsQueued, skipped, failures);
    }

    // Baca ulang status dari database (tanpa tracking) karena entitas premium di scope ini bisa sudah usang
    private static async Task<bool> IsStillPayableAsync(
        IApplicationDbContext context, PremiumId premiumId, InstallmentId installmentId, CancellationToken cancellationToken)
    {
        var premiumActive = await context.Premiums
            .AsNoTracking()
            .AnyAsync(p => p.Id == premiumId && p.Status == PremiumStatus.Active, cancellationToken);
        if (!premiumActive)
            return false;

        return await context.Installments
            .AsNoTracking()
            .AnyAsync(i => i.Id == installmentId
                           && i.Status != InstallmentStatus.Paid
                           && i.Status != InstallmentStatus.Cancelled, cancellationToken);
    }
}
