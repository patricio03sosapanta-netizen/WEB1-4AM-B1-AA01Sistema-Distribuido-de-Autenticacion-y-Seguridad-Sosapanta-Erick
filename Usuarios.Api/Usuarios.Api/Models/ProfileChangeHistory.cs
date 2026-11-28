namespace Usuarios.Api.Models;

public class ProfileChangeHistory
{
    public int Id { get; set; }
    public int UserProfileId { get; set; }
    public string ChangedByUserId { get; set; } = string.Empty;
    public string FieldName { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    public virtual UserProfile UserProfile { get; set; } = null!;
}