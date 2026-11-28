using System.Security.Claims;
using Auth.Api.DTOs.Auth;
using Auth.Api.DTOs.Google;
using Auth.Api.Models;
using Auth.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GoogleAuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtService _jwtService;
    private readonly IConfiguration _configuration;
    private readonly IUsersApiClient _usersApiClient;
    private readonly ILogger<GoogleAuthController> _logger;

    public GoogleAuthController(
        UserManager<ApplicationUser> userManager,
        IJwtService jwtService,
        IConfiguration configuration,
        IUsersApiClient usersApiClient,
        ILogger<GoogleAuthController> logger)
    {
        _userManager = userManager;
        _jwtService = jwtService;
        _configuration = configuration;
        _usersApiClient = usersApiClient;
        _logger = logger;
    }

    [HttpPost("login")]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginDto dto)
    {
        try
        {
            var googleClientId = _configuration["Authentication:Google:ClientId"];
            var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();

            if (!handler.CanReadToken(dto.IdToken))
                return Unauthorized(new { success = false, message = "Token inválido" });

            var token = handler.ReadJwtToken(dto.IdToken);

            // Validar issuer y audience
            var validIssuers = new[] { "accounts.google.com", "https://accounts.google.com" };
            if (!validIssuers.Contains(token.Issuer))
                return Unauthorized(new { success = false, message = "Emisor no válido" });

            if (token.Audiences.FirstOrDefault() != googleClientId)
                return Unauthorized(new { success = false, message = "Audiencia no válida" });

            if (token.ValidTo < DateTime.UtcNow)
                return Unauthorized(new { success = false, message = "Token expirado" });

            // Extraer claims
            var sub = token.Claims.FirstOrDefault(c => c.Type == "sub")?.Value;
            var email = token.Claims.FirstOrDefault(c => c.Type == "email")?.Value;
            var name = token.Claims.FirstOrDefault(c => c.Type == "name")?.Value ?? email;
            var emailVerified = token.Claims.FirstOrDefault(c => c.Type == "email_verified")?.Value;

            if (string.IsNullOrEmpty(sub) || string.IsNullOrEmpty(email))
                return Unauthorized(new { success = false, message = "Claims faltantes" });

            if (emailVerified != "true")
                return Unauthorized(new { success = false, message = "Email no verificado por Google" });

            // Buscar o crear usuario
            var user = await _userManager.FindByEmailAsync(email);

            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = name,
                    EmailConfirmed = true,
                    IsActive = true
                };

                var password = Guid.NewGuid().ToString("N");
                var result = await _userManager.CreateAsync(user, password);
                if (!result.Succeeded)
                    return StatusCode(500, new { success = false, message = "Error al crear usuario" });

                await _userManager.AddToRoleAsync(user, "Cliente");

                // Crear perfil
                try
                {
                    await _usersApiClient.CreateProfileAsync(user.Id, user.FullName, user.Email!);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creando perfil para usuario Google {UserId}", user.Id);
                }
            }

            // Vincular login externo
            var logins = await _userManager.GetLoginsAsync(user);
            if (!logins.Any(l => l.LoginProvider == "Google" && l.ProviderKey == sub))
            {
                await _userManager.AddLoginAsync(user, new UserLoginInfo("Google", sub, "Google"));
            }

            if (!user.IsActive)
                return Unauthorized(new { success = false, message = "Cuenta deshabilitada" });

            var role = (await _userManager.GetRolesAsync(user)).FirstOrDefault() ?? "Cliente";
            var jwt = _jwtService.GenerateToken(user, role);

            return Ok(new AuthResponseDto
            {
                Success = true,
                Message = "Login con Google exitoso",
                Data = jwt
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error en login con Google");
            return Unauthorized(new { success = false, message = "Token de Google inválido" });
        }
    }
}