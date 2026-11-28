namespace Usuarios.Api.DTOs;

public class ChangeHistoryDto
{
    public int Id { get; set; }
    public string ChangedByUserId { get; set; } = string.Empty;
    public string FieldName { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public DateTime ChangedAt { get; set; }
}