using FluentValidation;

namespace Chakra.Application.Features.Scheduler.Commands.RunDailyReminders;

public sealed class RunDailyRemindersCommandValidator : AbstractValidator<RunDailyRemindersCommand>
{
    public RunDailyRemindersCommandValidator()
    {
        RuleFor(x => x.Date)
            .NotNull().WithMessage("Query parameter 'date' (yyyy-MM-dd) is required.");
    }
}
