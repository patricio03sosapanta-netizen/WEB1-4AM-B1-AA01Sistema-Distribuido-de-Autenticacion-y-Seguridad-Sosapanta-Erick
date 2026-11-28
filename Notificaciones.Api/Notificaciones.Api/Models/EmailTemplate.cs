namespace Notificaciones.Api.Models;

public class EmailTemplate
{
    public int Id { get; set; }
    public string TemplateKey { get; set; } = string.Empty; // "Welcome", "PasswordReset", "ProfileUpdate"
    public string Subject { get; set; } = string.Empty;
    public string BodyTemplate { get; set; } = string.Empty; // HTML con {{placeholders}}
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}