namespace WebApplication1.Services.Interfaces;

public interface IEmailService
{
    Task SendOtpAsync(string toEmail, string code, string purpose);
}
