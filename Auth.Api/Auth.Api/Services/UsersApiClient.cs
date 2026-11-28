using System.Text;
using System.Text.Json;

namespace Auth.Api.Services;

public class UsersApiClient : IUsersApiClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<UsersApiClient> _logger;

    public UsersApiClient(
        IHttpClientFactory httpClientFactory,
        ILogger<UsersApiClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<bool> CreateProfileAsync(string userId, string fullName, string email)
    {
        var client = _httpClientFactory.CreateClient("UsuariosApi");

        var payload = new { usuarioId = userId, fullName, email };

        var content = new StringContent(
            JsonSerializer.Serialize(payload),
            Encoding.UTF8,
            "application/json");

        try
        {
            var response = await client.PostAsync("/api/profiles", content);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Perfil creado para usuario {UserId}", userId);
                return true;
            }

            _logger.LogWarning("Error al crear perfil. Status: {Status}", response.StatusCode);
            return false;
        }
        catch (TaskCanceledException ex) when (!ex.CancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Timeout al conectar con Usuarios.Api");
            throw;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error de conexión con Usuarios.Api");
            throw;
        }
    }
}