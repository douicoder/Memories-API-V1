namespace WebApplication1.Domains;

public class Question
{
    public Guid Id { get; set; }
    public Guid MemoryId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? Answer { get; set; }
    public bool IsAnswered { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? AnsweredAt { get; set; }

    // Navigation properties
    public Memory Memory { get; set; } = null!;
}
