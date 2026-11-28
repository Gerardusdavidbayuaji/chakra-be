namespace Chakra.Application.Features.Premium.Dtos;

public class CreatePremiumRequestDto
{
    public Guid UserId { get; set; }
    public decimal TotalAmount { get; set; }
    public int TenorMonths { get; set; }
    public int DueDayOfMonth { get; set; }
    public int GracePeriodDays { get; set; }
    public DateOnly StartDate { get; set; }
}