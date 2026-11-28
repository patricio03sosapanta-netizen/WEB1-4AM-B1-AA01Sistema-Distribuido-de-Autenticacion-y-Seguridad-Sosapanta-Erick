namespace Usuarios.Api.Services;

public interface INotificationsApiClient
{
    Task<bool> SendProfileUpdateEmailAsync(string toEmail, string fullName);
}