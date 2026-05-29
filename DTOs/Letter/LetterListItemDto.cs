namespace WebApplication1.DTOs.Letter;

public class LetterListItemDto
{
    public Guid Id { get; set; }

    public Guid ClientGeneratedId { get; set; }

    public string Title { get; set; } = string.Empty;

    public DateTime UserCreatedAt { get; set; }

    public DateTime ServerCreatedAt { get; set; }

    public DateTime UnlockDate { get; set; }

    public bool IsLocked { get; set; }

    public bool IsOpened { get; set; }
}
