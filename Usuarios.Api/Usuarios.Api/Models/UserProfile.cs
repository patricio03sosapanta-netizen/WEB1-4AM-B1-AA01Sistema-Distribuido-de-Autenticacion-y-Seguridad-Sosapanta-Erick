namespace Usuarios.Api.Models;

public class UserProfile
{
    public int Id { get; set; }

    // UsuarioId viene de AuthDB (identificador compartido, SIN FK)
    public string UsuarioId { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? DocumentNumber { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public DateTime? BirthDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public virtual ICollection<ProfileChangeHistory> ChangeHistory { get; set; } = new List<ProfileChangeHistory>();
}