using System.ComponentModel.DataAnnotations;

namespace Auth.Api.DTOs.Admin
{
    public class ToggleUserStatusDto
    {
        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        public bool IsActive { get; set; }
    }
}
