using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Usuarios.Api.DTOs;
using Usuarios.Api.Services;

namespace Usuarios.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProfilesController : ControllerBase
{
    private readonly IProfilesService _profilesService;
    private readonly ILogger<ProfilesController> _logger;

    public ProfilesController(
        IProfilesService profilesService,
        ILogger<ProfilesController> logger)
    {
        _profilesService = profilesService;
        _logger = logger;
    }

    // GET: api/profiles/me
    [HttpGet("me")]
    public async Task<IActionResult> GetMyProfile()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? User.FindFirstValue("sub");

        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { success = false, message = "Usuario no identificado" });

        var profile = await _profilesService.GetProfileByUserIdAsync(userId);

        if (profile == null)
            return NotFound(new { success = false, message = "Perfil no encontrado" });

        return Ok(profile);
    }

    // GET: api/profiles/{userId}
    [HttpGet("{userId}")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> GetProfileByUserId(string userId)
    {
        var profile = await _profilesService.GetProfileByUserIdAsync(userId);

        if (profile == null)
            return NotFound(new { success = false, message = "Perfil no encontrado" });

        return Ok(profile);
    }

    // POST: api/profiles
    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> CreateProfile([FromBody] CreateProfileDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { success = false, message = "Datos inválidos", errors = ModelState });

        try
        {
            var profile = await _profilesService.CreateProfileAsync(dto);
            return CreatedAtAction(nameof(GetProfileByUserId), new { userId = profile.UsuarioId }, profile);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creando perfil para usuario {UserId}", dto.UsuarioId);
            return StatusCode(500, new { success = false, message = "Error al crear el perfil" });
        }
    }

    // PUT: api/profiles/me
    [HttpPut("me")]
    public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateProfileDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? User.FindFirstValue("sub");

        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { success = false, message = "Usuario no identificado" });

        if (!ModelState.IsValid)
            return BadRequest(new { success = false, message = "Datos inválidos", errors = ModelState });

        var updatedProfile = await _profilesService.UpdateProfileAsync(userId, dto, userId);

        if (updatedProfile == null)
            return NotFound(new { success = false, message = "Perfil no encontrado" });

        return Ok(updatedProfile);
    }

    // GET: api/profiles/me/history
    [HttpGet("me/history")]
    public async Task<IActionResult> GetMyProfileHistory()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? User.FindFirstValue("sub");

        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { success = false, message = "Usuario no identificado" });

        var profile = await _profilesService.GetProfileByUserIdAsync(userId);
        if (profile == null)
            return NotFound(new { success = false, message = "Perfil no encontrado" });

        var history = await _profilesService.GetChangeHistoryAsync(profile.Id);
        return Ok(history);
    }
}