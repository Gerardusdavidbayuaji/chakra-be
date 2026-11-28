using Chakra.Domain.Entities.Enums;

namespace Chakra.Application.Features.Premium.Dtos;

public class PremiumResponseDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal BaseInstallmentAmount { get; set; }
    public int TenorMonths { get; set; }
    public int DueDayOfMonth { get; set; }
    public int GracePeriodDays { get; set; }
    public DateOnly StartDate { get; set; }
    public PremiumStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int PaidInstallmentCount { get; set; }
    public decimal RemainingAmount { get; set; }
    public DateOnly? NextDueDate { get; set; }
    public bool RemindersPaused { get; set; }
}
