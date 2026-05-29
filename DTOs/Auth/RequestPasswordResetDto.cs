using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs.Auth;

public class RequestPasswordResetDto
{
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    public string Email { get; set; } = string.Empty;
}
