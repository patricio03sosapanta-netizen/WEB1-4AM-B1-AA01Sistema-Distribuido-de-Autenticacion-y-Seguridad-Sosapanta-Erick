using System.ComponentModel.DataAnnotations;

namespace Auth.Api.DTOs.PasswordRecovery
{
    public class ForgotPasswordDto
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;
    }
}
