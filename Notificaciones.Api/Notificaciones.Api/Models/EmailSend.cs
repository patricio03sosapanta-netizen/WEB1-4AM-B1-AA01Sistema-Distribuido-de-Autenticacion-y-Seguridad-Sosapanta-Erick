namespace Notificaciones.Api.Models;

public class EmailSend
{
    public int Id { get; set; }
    public string ToEmail { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;

    // Estados: Pending, Sent, Failed
    public string Status { get; set; } = "Pending";
    public string? ErrorMessage { get; set; }
    public int RetryCount { get; set; } = 0;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SentAt { get; set; }

    // Tipo: Welcome, PasswordReset, ProfileUpdate
    public string NotificationType { get; set; } = string.Empty;

    // Referencia lógica (sin FK)
    public string? RelatedUserId { get; set; }
}