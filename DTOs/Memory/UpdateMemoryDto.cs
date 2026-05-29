using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs.Memory;

public class UpdateMemoryDto
{
    [StringLength(5000, MinimumLength = 1, ErrorMessage = "Content must be between 1 and 5000 characters")]
    public string? Content { get; set; }

    [StringLength(10, MinimumLength = 1, ErrorMessage = "Emoji must be between 1 and 10 characters")]
    public string? Emoji { get; set; }

    public List<IFormFile>? Images { get; set; }
}
