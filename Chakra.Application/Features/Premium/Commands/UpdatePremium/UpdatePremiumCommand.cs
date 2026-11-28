using Chakra.Application.Features.Premium.Dtos;
using Chakra.Application.Common;

namespace Chakra.Application.Features.Premium.Commands.UpdatePremium;

public class UpdatePremiumCommand : IAdminRequest<Result<PremiumResponseDto>>
{
        public Guid Id { get; set; }
        public decimal TotalAmount { get; set; }
        public int TenorMonths { get; set; }
        public int DueDayOfMonth { get; set; }
        public int GracePeriodDays { get; set; }
        public DateOnly StartDate { get; set; }
}
