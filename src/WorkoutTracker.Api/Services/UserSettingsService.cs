using WorkoutTracker.Api.Repositories;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Services;

/// <summary>Reads and changes the signed-in user's settings, and nobody else's.</summary>
public sealed class UserSettingsService(IUserSettingsRepository repository, ICurrentUser currentUser)
{
    public async Task<UserSettingsDto> GetAsync(CancellationToken cancellationToken)
    {
        var settings = await repository.GetAsync(currentUser.Id, cancellationToken) ?? new UserSettings();
        return new UserSettingsDto(settings.WeightUnit, settings.DistanceUnit);
    }

    public async Task<UserSettingsDto> UpdateAsync(UserSettingsDto update, CancellationToken cancellationToken)
    {
        await repository.SaveAsync(currentUser.Id, update.WeightUnit, update.DistanceUnit, cancellationToken);
        return update;
    }
}
