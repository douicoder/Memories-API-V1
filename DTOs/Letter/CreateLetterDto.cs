using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs.Letter;

public class CreateLetterDto
{
    [Required(ErrorMessage = "ClientGeneratedId is required")]
    public Guid ClientGeneratedId { get; set; }

    [Required(ErrorMessage = "Title is required")]
    [StringLength(500, MinimumLength = 1, ErrorMessage = "Title must be between 1 and 500 characters")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Content is required")]
    [StringLength(10000, MinimumLength = 1, ErrorMessage = "Content must be between 1 and 10000 characters")]
    public string Content { get; set; } = string.Empty;

    [Required(ErrorMessage = "CreatedAt is required")]
    public DateTime CreatedAt { get; set; }

    [Required(ErrorMessage = "UnlockDate is required")]
    public DateTime UnlockDate { get; set; }
}
