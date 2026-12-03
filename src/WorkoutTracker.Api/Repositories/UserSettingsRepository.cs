using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Api.Data;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Repositories;

/// <summary>
/// Data access for user settings. Every method takes the owner's user ID and
/// only touches that user's row.
/// </summary>
public interface IUserSettingsRepository
{
    Task<UserSettings?> GetAsync(Guid userId, CancellationToken cancellationToken);

    Task SaveAsync(Guid userId, WeightUnit weightUnit, DistanceUnit distanceUnit, CancellationToken cancellationToken);
}

public sealed class UserSettingsRepository(AppDbContext db) : IUserSettingsRepository
{
    public Task<UserSettings?> GetAsync(Guid userId, CancellationToken cancellationToken) =>
        db.UserSettings.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId, cancellationToken);

    public async Task SaveAsync(Guid userId, WeightUnit weightUnit, DistanceUnit distanceUnit, CancellationToken cancellationToken)
    {
        var settings = await db.UserSettings.SingleOrDefaultAsync(s => s.UserId == userId, cancellationToken);
        if (settings is null)
        {
            settings = new UserSettings { UserId = userId };
            db.UserSettings.Add(settings);
        }

        settings.WeightUnit = weightUnit;
        settings.DistanceUnit = distanceUnit;
        await db.SaveChangesAsync(cancellationToken);
    }
}
