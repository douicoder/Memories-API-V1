namespace WebApplication1.DTOs.Question;

public class QuestionListItemDto
{
    public Guid Id { get; set; }
    public Guid MemoryId { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool IsAnswered { get; set; }
    public DateTime CreatedAt { get; set; }
}
