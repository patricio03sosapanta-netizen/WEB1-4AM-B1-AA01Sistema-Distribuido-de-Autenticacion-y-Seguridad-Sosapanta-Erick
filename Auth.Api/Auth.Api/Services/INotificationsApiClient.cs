namespace Auth.Api.Services;

public interface INotificationsApiClient
{
    Task<bool> SendWelcomeEmailAsync(string toEmail, string fullName);
    Task<bool> SendPasswordResetEmailAsync(string toEmail, string resetLink);
}