using Chakra.Application.Features.Premium.Dtos;
using Chakra.Application.Common;

namespace Chakra.Application.Features.Premium.Commands.ResumeReminders;

public record ResumeRemindersCommand(Guid PremiumId) : IAdminRequest<Result<PremiumResponseDto>>;
