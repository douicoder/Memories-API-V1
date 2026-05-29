using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs.Letter;

public class UpdateLetterDto
{
    [StringLength(500, MinimumLength = 1, ErrorMessage = "Title must be between 1 and 500 characters")]
    public string? Title { get; set; }

    [StringLength(10000, MinimumLength = 1, ErrorMessage = "Content must be between 1 and 10000 characters")]
    public string? Content { get; set; }
}
