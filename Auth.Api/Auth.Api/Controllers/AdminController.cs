using Auth.Api.DTOs.Admin;
using Auth.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Administrador")]
public class AdminController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public AdminController(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers()
    {
        var users = await _userManager.Users.ToListAsync();
        var result = new List<UserListDto>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            result.Add(new UserListDto
            {
                Id = user.Id,
                Email = user.Email!,
                FullName = user.FullName,
                Role = roles.FirstOrDefault() ?? "Cliente",
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt
            });
        }

        return Ok(result);
    }

    [HttpPut("users/role")]
    public async Task<IActionResult> UpdateRole([FromBody] UpdateRoleDto dto)
    {
        var user = await _userManager.FindByIdAsync(dto.UserId);
        if (user == null)
            return NotFound(new { success = false, message = "Usuario no encontrado" });

        var validRoles = new[] { "Cliente", "Administrador" };
        if (!validRoles.Contains(dto.NewRole))
            return BadRequest(new { success = false, message = "Rol inválido" });

        var currentRoles = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, currentRoles);
        await _userManager.AddToRoleAsync(user, dto.NewRole);

        return Ok(new { success = true, message = "Rol actualizado" });
    }

    [HttpPut("users/status")]
    public async Task<IActionResult> ToggleStatus([FromBody] ToggleUserStatusDto dto)
    {
        var user = await _userManager.FindByIdAsync(dto.UserId);
        if (user == null)
            return NotFound(new { success = false, message = "Usuario no encontrado" });

        // Proteger al último administrador
        if (!dto.IsActive)
        {
            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Contains("Administrador"))
            {
                var activeAdmins = await _userManager.GetUsersInRoleAsync("Administrador");
                if (activeAdmins.Count(a => a.IsActive) <= 1)
                    return BadRequest(new { success = false, message = "No se puede deshabilitar al último administrador activo" });
            }
        }

        user.IsActive = dto.IsActive;
        await _userManager.UpdateAsync(user);

        return Ok(new { success = true, message = "Estado actualizado" });
    }
}