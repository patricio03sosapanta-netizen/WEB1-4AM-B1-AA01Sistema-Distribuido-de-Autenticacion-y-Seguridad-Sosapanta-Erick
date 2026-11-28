using Microsoft.EntityFrameworkCore;
using Usuarios.Api.Data;
using Usuarios.Api.DTOs;
using Usuarios.Api.Models;

namespace Usuarios.Api.Services;

public class ProfilesService : IProfilesService
{
    private readonly UsuariosDbContext _dbContext;
    private readonly INotificationsApiClient _notificationsClient;
    private readonly ILogger<ProfilesService> _logger;

    public ProfilesService(
        UsuariosDbContext dbContext,
        INotificationsApiClient notificationsClient,
        ILogger<ProfilesService> logger)
    {
        _dbContext = dbContext;
        _notificationsClient = notificationsClient;
        _logger = logger;
    }

    public async Task<ProfileDto?> GetProfileByUserIdAsync(string userId)
    {
        var profile = await _dbContext.UserProfiles
            .FirstOrDefaultAsync(p => p.UsuarioId == userId);

        return profile == null ? null : MapToDto(profile);
    }

    public async Task<ProfileDto> CreateProfileAsync(CreateProfileDto dto)
    {
        var profile = new UserProfile
        {
            UsuarioId = dto.UsuarioId,
            FullName = dto.FullName,
            Email = dto.Email,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _dbContext.UserProfiles.Add(profile);
        await _dbContext.SaveChangesAsync();

        return MapToDto(profile);
    }

    public async Task<ProfileDto?> UpdateProfileAsync(string userId, UpdateProfileDto dto, string changedByUserId)
    {
        var profile = await _dbContext.UserProfiles
            .FirstOrDefaultAsync(p => p.UsuarioId == userId);

        if (profile == null)
            return null;

        var changes = new List<(string Field, string? Old, string? New)>();

        if (dto.DocumentNumber != profile.DocumentNumber)
            changes.Add(("DocumentNumber", profile.DocumentNumber, dto.DocumentNumber));

        if (dto.PhoneNumber != profile.PhoneNumber)
            changes.Add(("PhoneNumber", profile.PhoneNumber, dto.PhoneNumber));

        if (dto.Address != profile.Address)
            changes.Add(("Address", profile.Address, dto.Address));

        if (dto.City != profile.City)
            changes.Add(("City", profile.City, dto.City));

        if (dto.BirthDate != profile.BirthDate)
            changes.Add(("BirthDate", profile.BirthDate?.ToString("yyyy-MM-dd"), dto.BirthDate?.ToString("yyyy-MM-dd")));

        // Aplicar cambios
        profile.DocumentNumber = dto.DocumentNumber;
        profile.PhoneNumber = dto.PhoneNumber;
        profile.Address = dto.Address;
        profile.City = dto.City;
        profile.BirthDate = dto.BirthDate;
        profile.UpdatedAt = DateTime.UtcNow;

        // Registrar historial
        foreach (var (field, oldVal, newVal) in changes)
        {
            _dbContext.ProfileChangeHistories.Add(new ProfileChangeHistory
            {
                UserProfileId = profile.Id,
                ChangedByUserId = changedByUserId,
                FieldName = field,
                OldValue = oldVal,
                NewValue = newVal,
                ChangedAt = DateTime.UtcNow
            });
        }

        await _dbContext.SaveChangesAsync();

        // Enviar notificación (no crítico)
        if (changes.Count > 0)
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    await _notificationsClient.SendProfileUpdateEmailAsync(profile.Email, profile.FullName);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "No se pudo enviar notificación de actualización de perfil");
                }
            });
        }

        return MapToDto(profile);
    }

    public async Task<List<ChangeHistoryDto>> GetChangeHistoryAsync(int profileId)
    {
        var history = await _dbContext.ProfileChangeHistories
            .Where(h => h.UserProfileId == profileId)
            .OrderByDescending(h => h.ChangedAt)
            .ToListAsync();

        return history.Select(h => new ChangeHistoryDto
        {
            Id = h.Id,
            ChangedByUserId = h.ChangedByUserId,
            FieldName = h.FieldName,
            OldValue = h.OldValue,
            NewValue = h.NewValue,
            ChangedAt = h.ChangedAt
        }).ToList();
    }

    private static ProfileDto MapToDto(UserProfile profile)
    {
        return new ProfileDto
        {
            Id = profile.Id,
            UsuarioId = profile.UsuarioId,
            FullName = profile.FullName,
            Email = profile.Email,
            DocumentNumber = profile.DocumentNumber,
            PhoneNumber = profile.PhoneNumber,
            Address = profile.Address,
            City = profile.City,
            BirthDate = profile.BirthDate,
            CreatedAt = profile.CreatedAt,
            UpdatedAt = profile.UpdatedAt
        };
    }
}