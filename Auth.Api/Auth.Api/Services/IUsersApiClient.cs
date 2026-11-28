namespace Auth.Api.Services;

public interface IUsersApiClient
{
    Task<bool> CreateProfileAsync(string userId, string fullName, string email);
}