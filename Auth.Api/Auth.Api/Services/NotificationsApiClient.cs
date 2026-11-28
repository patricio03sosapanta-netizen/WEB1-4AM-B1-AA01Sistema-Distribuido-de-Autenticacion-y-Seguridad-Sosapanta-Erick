using System.Text;
using System.Text.Json;

namespace Auth.Api.Services;

public class NotificationsApiClient : INotificationsApiClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<NotificationsApiClient> _logger;

    public NotificationsApiClient(
        IHttpClientFactory httpClientFactory,
        ILogger<NotificationsApiClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<bool> SendWelcomeEmailAsync(string toEmail, string fullName)
    {
        return await SendAsync(toEmail, "Welcome", new { fullName });
    }

    public async Task<bool> SendPasswordResetEmailAsync(string toEmail, string resetLink)
    {
        return await SendAsync(toEmail, "PasswordReset", new { resetLink });
    }

    private async Task<bool> SendAsync(string toEmail, string templateKey, object placeholders)
    {
        var client = _httpClientFactory.CreateClient("NotificacionesApi");

        var payload = new { toEmail, templateKey, placeholders };

        var content = new StringContent(
            JsonSerializer.Serialize(payload),
            Encoding.UTF8,
            "application/json");

        try
        {
            var response = await client.PostAsync("/api/emails/send", content);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error enviando correo {Template} a {Email}", templateKey, toEmail);
            return false;
        }
    }
}