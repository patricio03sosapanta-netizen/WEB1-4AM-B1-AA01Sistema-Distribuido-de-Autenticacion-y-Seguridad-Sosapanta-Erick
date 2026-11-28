using System.ComponentModel.DataAnnotations;
namespace Auth.Api.DTOs.Google
{
    public class GoogleLoginDto
    {
        [Required]
        public string IdToken { get; set; } = string.Empty;
    }
}
