namespace WebApplication1.DTOs.Letter;

public class LetterResponseDto
{
    public Guid Id { get; set; }

    public Guid ClientGeneratedId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Content { get; set; }

    public DateTime UserCreatedAt { get; set; }

    public DateTime ServerCreatedAt { get; set; }

    public DateTime UnlockDate { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public bool IsOpened { get; set; }

    public DateTime? OpenedAt { get; set; }

    public bool IsLocked { get; set; }
}
