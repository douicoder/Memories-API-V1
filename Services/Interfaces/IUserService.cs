using WebApplication1.DTOs.Auth;

namespace WebApplication1.Services.Interfaces;

public interface IUserService
{
    Task<AuthResponseDto> RegisterAsync(RegisterDto dto);
    Task<AuthResponseDto> LoginAsync(LoginDto dto);
    Task ChangePasswordAsync(Guid userId, ChangePasswordDto dto);
    Task VerifyEmailAsync(VerifyEmailDto dto);
    Task ResendVerificationCodeAsync(ResendCodeDto dto);
    Task RequestPasswordResetAsync(RequestPasswordResetDto dto);
    Task ResetPasswordAsync(ResetPasswordDto dto);
    Task DeleteAllUsersAsync();
}
