using System.Security.Cryptography;
using Auth.Api.DTOs.PasswordRecovery;
using Auth.Api.Models;
using Auth.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PasswordRecoveryController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly Auth.Api.Data.AuthDbContext _dbContext;
    private readonly INotificationsApiClient _notificationsApiClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<PasswordRecoveryController> _logger;

    public PasswordRecoveryController(
        UserManager<ApplicationUser> userManager,
        Auth.Api.Data.AuthDbContext dbContext,
        INotificationsApiClient notificationsApiClient,
        IConfiguration configuration,
        ILogger<PasswordRecoveryController> logger)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _notificationsApiClient = notificationsApiClient;
        _configuration = configuration;
        _logger = logger;
    }

    [HttpPost("forgot")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
    {
        // Respuesta genérica (no revelar si el email existe)
        var user = await _userManager.FindByEmailAsync(dto.Email);

        if (user != null && user.IsActive)
        {
            var tokenBytes = RandomNumberGenerator.GetBytes(32);
            var plainToken = Convert.ToBase64String(tokenBytes);
            var tokenHash = HashToken(plainToken);

            var resetToken = new PasswordResetToken
            {
                UserId = user.Id,
                TokenHash = tokenHash,
                ExpiresAt = DateTime.UtcNow.AddHours(1)
            };

            _dbContext.PasswordResetTokens.Add(resetToken);
            await _dbContext.SaveChangesAsync();

            var frontendUrl = _configuration["Frontend:ResetPasswordUrl"] ?? "http://localhost:4200/reset-password";
            var resetLink = $"{frontendUrl}?token={plainToken}&email={Uri.EscapeDataString(dto.Email)}";

            try
            {
                await _notificationsApiClient.SendPasswordResetEmailAsync(dto.Email, resetLink);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error enviando correo de recuperación");
                // No exponer el error al cliente
            }
        }

        return Ok(new { success = true, message = "Si el correo existe, recibirás un enlace de recuperación" });
    }

    [HttpPost("reset")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email);
        if (user == null)
            return BadRequest(new { success = false, message = "Token inválido o expirado" });

        var tokenHash = HashToken(dto.Token);
        var resetToken = await _dbContext.PasswordResetTokens
            .FirstOrDefaultAsync(t => t.UserId == user.Id && t.TokenHash == tokenHash);

        if (resetToken == null || resetToken.IsUsed || resetToken.ExpiresAt < DateTime.UtcNow)
            return BadRequest(new { success = false, message = "Token inválido o expirado" });

        var removeResult = await _userManager.RemovePasswordAsync(user);
        if (!removeResult.Succeeded)
            return BadRequest(new { success = false, message = "Error al actualizar contraseña" });

        var addResult = await _userManager.AddPasswordAsync(user, dto.NewPassword);
        if (!addResult.Succeeded)
            return BadRequest(new { success = false, message = "Error al actualizar contraseña" });

        resetToken.IsUsed = true;
        await _dbContext.SaveChangesAsync();

        return Ok(new { success = true, message = "Contraseña actualizada exitosamente" });
    }

    private static string HashToken(string token)
    {
        var bytes = SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token));
        return Convert.ToBase64String(bytes);
    }
}