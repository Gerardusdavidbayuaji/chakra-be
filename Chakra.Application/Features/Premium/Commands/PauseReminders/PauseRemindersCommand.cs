using Chakra.Application.Features.Premium.Dtos;
using Chakra.Application.Common;

namespace Chakra.Application.Features.Premium.Commands.PauseReminders;

public record PauseRemindersCommand(Guid PremiumId) : IAdminRequest<Result<PremiumResponseDto>>;
