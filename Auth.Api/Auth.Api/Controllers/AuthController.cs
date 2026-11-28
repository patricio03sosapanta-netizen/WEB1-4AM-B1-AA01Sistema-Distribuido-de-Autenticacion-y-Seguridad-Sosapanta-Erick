using Auth.Api.DTOs.Auth;
using Auth.Api.Models;
using Auth.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Auth.Api.Controllers
{

    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IJwtService _jwtService;
        private readonly IUsersApiClient _usersApiClient;
        private readonly INotificationsApiClient _notificationsApiClient;
        private readonly ILogger<AuthController> _logger;

        private const int MAX_FAILED_ATTEMPTS = 5;

        public AuthController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IJwtService jwtService,
            IUsersApiClient usersApiClient,
            INotificationsApiClient notificationsApiClient,
            ILogger<AuthController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _jwtService = jwtService;
            _usersApiClient = usersApiClient;
            _notificationsApiClient = notificationsApiClient;
            _logger = logger;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Datos inválidos", errors = ModelState });

            var existingUser = await _userManager.FindByEmailAsync(dto.Email);
            if (existingUser != null)
                return Conflict(new { success = false, message = "El correo ya está registrado" });

            var user = new ApplicationUser
            {
                UserName = dto.Email,
                Email = dto.Email,
                FullName = dto.FullName,
                EmailConfirmed = true,
                IsActive = true
            };

            var result = await _userManager.CreateAsync(user, dto.Password);
            if (!result.Succeeded)
                return BadRequest(new { success = false, message = "Error al crear usuario", errors = result.Errors });

            await _userManager.AddToRoleAsync(user, "Cliente");

            // Crear perfil en Usuarios.Api (compensación si falla)
            try
            {
                var profileCreated = await _usersApiClient.CreateProfileAsync(user.Id, user.FullName, user.Email!);
                if (!profileCreated)
                {
                    // Compensación: desactivar usuario si el perfil falla
                    user.IsActive = false;
                    await _userManager.UpdateAsync(user);
                    return StatusCode(500, new { success = false, message = "Error al crear el perfil. Cuenta no activada." });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fallo al crear perfil para usuario {UserId}", user.Id);
                user.IsActive = false;
                await _userManager.UpdateAsync(user);
                return StatusCode(503, new { success = false, message = "Servicio de perfiles no disponible. Cuenta no activada." });
            }

            // Enviar correo de bienvenida (no crítico)
            _ = Task.Run(async () => await _notificationsApiClient.SendWelcomeEmailAsync(user.Email!, user.FullName));

            return Ok(new { success = true, message = "Usuario registrado exitosamente" });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
                return Unauthorized(new { success = false, message = "Credenciales inválidas" });

            if (!user.IsActive)
                return Unauthorized(new { success = false, message = "Cuenta deshabilitada" });

            if (user.FailedLoginAttempts >= MAX_FAILED_ATTEMPTS)
                return Unauthorized(new { success = false, message = "Cuenta bloqueada por intentos fallidos" });

            var result = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, lockoutOnFailure: true);

            if (!result.Succeeded)
            {
                user.FailedLoginAttempts++;
                await _userManager.UpdateAsync(user);

                if (user.FailedLoginAttempts >= MAX_FAILED_ATTEMPTS)
                    return Unauthorized(new { success = false, message = "Cuenta bloqueada por intentos fallidos" });

                return Unauthorized(new { success = false, message = "Credenciales inválidas" });
            }

            user.FailedLoginAttempts = 0;
            await _userManager.UpdateAsync(user);

            var role = (await _userManager.GetRolesAsync(user)).FirstOrDefault() ?? "Cliente";
            var token = _jwtService.GenerateToken(user, role);

            return Ok(new AuthResponseDto
            {
                Success = true,
                Message = "Login exitoso",
                Data = token
            });
        }

    }
}
