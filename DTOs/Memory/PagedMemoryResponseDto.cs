namespace WebApplication1.DTOs.Memory;

public class PagedMemoryResponseDto
{
    public List<MemoryListItemDto> Items { get; set; } = new();
    public DateTime? NextCursor { get; set; }
    public bool HasMore { get; set; }
}
