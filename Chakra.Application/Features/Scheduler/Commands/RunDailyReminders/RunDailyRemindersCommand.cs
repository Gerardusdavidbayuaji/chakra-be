using Chakra.Application.Common;

namespace Chakra.Application.Features.Scheduler.Commands.RunDailyReminders;

// Hanya untuk uji coba jadwal pengingat di Development. Efeknya nyata (transaksi Snap + pesan Telegram).
public sealed record RunDailyRemindersCommand(DateOnly? Date) : IAdminRequest<Result<DailyReminderResult>>;
