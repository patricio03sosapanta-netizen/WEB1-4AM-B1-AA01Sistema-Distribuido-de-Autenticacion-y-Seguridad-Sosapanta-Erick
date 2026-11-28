namespace Auth.Api.DTOs.Auth
{
    public class AuthResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public TokenResponseDto? Data { get; set; }
    }
}
