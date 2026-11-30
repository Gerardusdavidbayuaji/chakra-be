using Chakra.Application.Common;
using MediatR;

namespace Chakra.Application.Features.Scheduler.Commands.RunDailyReminders;

internal sealed class RunDailyRemindersCommandHandler : IRequestHandler<RunDailyRemindersCommand, Result<DailyReminderResult>>
{
    private readonly DailyReminderService _service;

    public RunDailyRemindersCommandHandler(DailyReminderService service)
    {
        _service = service;
    }

    public async Task<Result<DailyReminderResult>> Handle(RunDailyRemindersCommand request, CancellationToken cancellationToken)
    {
        // Date dijamin terisi oleh validator
        var result = await _service.RunAsync(request.Date!.Value, cancellationToken);
        return Result<DailyReminderResult>.Success(result);
    }
}
