namespace Notificaciones.Api.Services;

public class SmtpResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
}

public interface ISmtpService
{
    Task<SmtpResult> SendEmailAsync(string toEmail, string subject, string htmlBody);
}