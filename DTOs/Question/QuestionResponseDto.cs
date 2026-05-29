namespace WebApplication1.DTOs.Question;

public class QuestionResponseDto
{
    public Guid Id { get; set; }
    public Guid MemoryId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? Answer { get; set; }
    public bool IsAnswered { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? AnsweredAt { get; set; }
}
