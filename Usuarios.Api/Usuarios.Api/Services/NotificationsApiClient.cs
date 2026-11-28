using System.Text;
using System.Text.Json;

namespace Usuarios.Api.Services;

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

    public async Task<bool> SendProfileUpdateEmailAsync(string toEmail, string fullName)
    {
        var client = _httpClientFactory.CreateClient("NotificacionesApi");

        var payload = new
        {
            toEmail,
            templateKey = "ProfileUpdate",
            placeholders = new { fullName }
        };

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
            _logger.LogError(ex, "Error enviando notificación de actualización de perfil a {Email}", toEmail);
            return false;
        }
    }
}