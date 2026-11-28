using System.ComponentModel.DataAnnotations;

namespace Auth.Api.DTOs.Admin
{
    public class UpdateRoleDto
    {

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        public string NewRole { get; set; } = string.Empty;
    }
}
