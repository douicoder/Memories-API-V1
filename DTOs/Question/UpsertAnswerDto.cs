namespace WebApplication1.DTOs.Question;

using System.ComponentModel.DataAnnotations;

public class UpsertAnswerDto
{
    [Required(ErrorMessage = "Answer is required")]
    [StringLength(5000, MinimumLength = 1, ErrorMessage = "Answer must be between 1 and 5000 characters")]
    public string Answer { get; set; } = string.Empty;
}
