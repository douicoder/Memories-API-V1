using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs.Memory;

public class CreateMemoryDto
{
    [Required(ErrorMessage = "ClientGeneratedId is required")]
    public Guid ClientGeneratedId { get; set; }

    [Required(ErrorMessage = "Title is required")]
    [MaxLength(120, ErrorMessage = "Title must not exceed 120 characters")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Content is required")]
    [StringLength(5000, MinimumLength = 1, ErrorMessage = "Content must be between 1 and 5000 characters")]
    public string Content { get; set; } = string.Empty;

    [Required(ErrorMessage = "Emoji is required")]
    [StringLength(10, MinimumLength = 1, ErrorMessage = "Emoji must be between 1 and 10 characters")]
    public string Emoji { get; set; } = string.Empty;

    [Required(ErrorMessage = "CreatedAt is required")]
    public DateTime CreatedAt { get; set; }

    public List<IFormFile>? Images { get; set; }

    public bool GenerateQuestions { get; set; } = true;
}
