namespace WebApplication1.DTOs.Letter;

public class PagedLetterResponseDto
{
    public List<LetterListItemDto> Items { get; set; } = new();
    public DateTime? NextCursor { get; set; }
    public bool HasMore { get; set; }
}
