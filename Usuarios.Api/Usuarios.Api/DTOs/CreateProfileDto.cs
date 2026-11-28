using System.ComponentModel.DataAnnotations;

namespace Usuarios.Api.DTOs;

public class CreateProfileDto
{
    [Required]
    public string UsuarioId { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
}