namespace Chakra.Application.Features.Users.Dtos;

public class CurrentUserResponseDto
{
    public Guid Id { get; set; }
    public required string Name { get; set; } = string.Empty;
    public required string Email { get; set; } = string.Empty;
    public string? SupabaseAuthId { get; set; }
    public long? TelegramChatId { get; set; }
    public DateTime CreatedAt { get; set; }
}
