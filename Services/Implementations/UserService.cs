using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using WebApplication1.Data;
using WebApplication1.Domains;
using WebApplication1.DTOs.Auth;
using WebApplication1.Services.Interfaces;

namespace WebApplication1.Services.Implementations;

public class UserService : IUserService
{
    private const string EmailVerificationThing = "EmailVerification";
    private const string ForgotPasswordThing = "ForgotPassword";
    private static readonly TimeSpan OtpLifetime = TimeSpan.FromMinutes(5);

    private readonly AppDbContext _context;
    private readonly PasswordHasher<User> _passwordHasher;
    private readonly IConfiguration _configuration;
    private readonly IEmailService _emailService;

    public UserService(
        AppDbContext context,
        PasswordHasher<User> passwordHasher,
        IConfiguration configuration,
        IEmailService emailService)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _configuration = configuration;
        _emailService = emailService;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        // Validate password length explicitly
        if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 8)
        {
            throw new InvalidOperationException("Password must be at least 8 characters long.");
        }

        if (dto.Password != dto.ConfirmPassword)
        {
            throw new InvalidOperationException("Passwords do not match.");
        }

        var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (existingUser != null)
        {
            throw new InvalidOperationException($"Email '{dto.Email}' is already registered.");
        }

        var existingUsername = await _context.Users.FirstOrDefaultAsync(u => u.Username == dto.Username);
        if (existingUsername != null)
        {
            throw new InvalidOperationException($"Username '{dto.Username}' is already taken.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = dto.Username,
            Email = dto.Email,
            CreatedAt = DateTime.UtcNow,
            IsEmailVerified = false
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var verificationCode = GenerateOtpCode();
        await StoreOtpCodeAsync(user.Email, verificationCode, EmailVerificationThing);
        await _emailService.SendOtpAsync(user.Email, verificationCode, EmailVerificationThing);

        var token = GenerateJwtToken(user);
        return new AuthResponseDto
        {
            Token = token,
            Username = user.Username,
            Email = user.Email,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        };
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (user == null)
        {
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        if (!user.IsEmailVerified)
        {
            var verificationCode = GenerateOtpCode();
            await StoreOtpCodeAsync(user.Email, verificationCode, EmailVerificationThing);
            await _emailService.SendOtpAsync(user.Email, verificationCode, EmailVerificationThing);
            throw new InvalidOperationException("Email not verified. Verification code sent.");
        }

        var token = GenerateJwtToken(user);
        return new AuthResponseDto
        {
            Token = token,
            Username = user.Username,
            Email = user.Email,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        };
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.NewPassword) || dto.NewPassword.Length < 8)
        {
            throw new InvalidOperationException("New password must be at least 8 characters long.");
        }

        if (dto.NewPassword != dto.ConfirmPassword)
        {
            throw new InvalidOperationException("Passwords do not match.");
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
        {
            throw new KeyNotFoundException("User not found.");
        }

        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.CurrentPassword);
        if (result == PasswordVerificationResult.Failed)
        {
            throw new UnauthorizedAccessException("Current password is incorrect.");
        }

        user.PasswordHash = _passwordHasher.HashPassword(user, dto.NewPassword);
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
    }

    public async Task VerifyEmailAsync(VerifyEmailDto dto)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (user == null)
        {
            throw new KeyNotFoundException("User with this email not found.");
        }

        var codeEntity = await ValidateLatestCodeAsync(dto.Email, dto.Code, EmailVerificationThing);

        user.IsEmailVerified = true;
        _context.CodesTable.Remove(codeEntity);
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
    }

    public async Task ResendVerificationCodeAsync(ResendCodeDto dto)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (user == null)
        {
            throw new KeyNotFoundException("User with this email not found.");
        }

        if (user.IsEmailVerified)
        {
            throw new InvalidOperationException("Email is already verified.");
        }

        var code = GenerateOtpCode();
        await StoreOtpCodeAsync(user.Email, code, EmailVerificationThing);
        await _emailService.SendOtpAsync(user.Email, code, EmailVerificationThing);
    }

    public async Task RequestPasswordResetAsync(RequestPasswordResetDto dto)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (user == null)
        {
            throw new KeyNotFoundException("User with this email not found.");
        }

        var code = GenerateOtpCode();
        await StoreOtpCodeAsync(user.Email, code, ForgotPasswordThing);
        await _emailService.SendOtpAsync(user.Email, code, ForgotPasswordThing);
    }

    public async Task ResetPasswordAsync(ResetPasswordDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.NewPassword) || dto.NewPassword.Length < 8)
        {
            throw new InvalidOperationException("New password must be at least 8 characters long.");
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (user == null)
        {
            throw new KeyNotFoundException("User with this email not found.");
        }

        var codeEntity = await ValidateLatestCodeAsync(dto.Email, dto.Code, ForgotPasswordThing);

        user.PasswordHash = _passwordHasher.HashPassword(user, dto.NewPassword);
        _context.CodesTable.Remove(codeEntity);
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAllUsersAsync()
    {
        _context.Users.RemoveRange(_context.Users);
        await _context.SaveChangesAsync();
    }

    private string GenerateJwtToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim("UserId", user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.Username)
        };

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string GenerateOtpCode()
    {
        return RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
    }

    private async Task StoreOtpCodeAsync(string email, string code, string purpose)
    {
        var codeEntity = new CodesTable
        {
            Id = Guid.NewGuid(),
            Email = email,
            Code = code,
            Thing = purpose,
            ExpiryDateTime = DateTime.UtcNow.Add(OtpLifetime)
        };

        _context.CodesTable.Add(codeEntity);
        await _context.SaveChangesAsync();
    }

    private async Task<CodesTable> ValidateLatestCodeAsync(string email, string code, string purpose)
    {
        var latestCode = await _context.CodesTable
            .Where(c => c.Email == email && c.Thing == purpose)
            .OrderByDescending(c => c.ExpiryDateTime)
            .FirstOrDefaultAsync();

        if (latestCode == null || latestCode.Code != code)
        {
            throw new InvalidOperationException("Invalid verification code.");
        }

        if (latestCode.ExpiryDateTime < DateTime.UtcNow)
        {
            throw new InvalidOperationException("Verification code has expired.");
        }

        return latestCode;
    }
}
