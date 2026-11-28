using System.ComponentModel.DataAnnotations;

namespace Notificaciones.Api.DTOs;

public class SendEmailDto
{
    [Required, EmailAddress]
    public string ToEmail { get; set; } = string.Empty;

    [Required]
    public string TemplateKey { get; set; } = string.Empty;

    // Placeholders dinámicos (ej: fullName, resetLink)
    public Dictionary<string, string>? Placeholders { get; set; }

    public string? RelatedUserId { get; set; }
}