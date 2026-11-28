using Usuarios.Api.DTOs;

namespace Usuarios.Api.Services;

public interface IProfilesService
{
    Task<ProfileDto?> GetProfileByUserIdAsync(string userId);
    Task<ProfileDto> CreateProfileAsync(CreateProfileDto dto);
    Task<ProfileDto?> UpdateProfileAsync(string userId, UpdateProfileDto dto, string changedByUserId);
    Task<List<ChangeHistoryDto>> GetChangeHistoryAsync(int profileId);
}