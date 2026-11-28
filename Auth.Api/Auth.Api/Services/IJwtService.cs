using Auth.Api.DTOs.Auth;
using Auth.Api.Models;

namespace Auth.Api.Services
{
    public interface IJwtService
    {
        TokenResponseDto GenerateToken(ApplicationUser user, string role);
    }
}

