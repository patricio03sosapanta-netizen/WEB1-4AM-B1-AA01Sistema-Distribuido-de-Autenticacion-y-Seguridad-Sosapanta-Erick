using System.ComponentModel.DataAnnotations;

namespace Usuarios.Api.DTOs;

public class UpdateProfileDto
{
    [MaxLength(20)]
    public string? DocumentNumber { get; set; }

    [Phone]
    public string? PhoneNumber { get; set; }

    [MaxLength(200)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    public DateTime? BirthDate { get; set; }
}