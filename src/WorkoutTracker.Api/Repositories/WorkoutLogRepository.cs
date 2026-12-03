using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Api.Data;

namespace WorkoutTracker.Api.Repositories;

/// <summary>
/// Reads a user's logged workouts (sessions and sets). Every method takes the
/// owner's user ID and only reads that user's records.
/// </summary>
public interface IWorkoutLogRepository
{
    /// <summary>True when the user has at least one set (not deleted) in their session on a date.</summary>
    Task<bool> HasLoggedSetOnAsync(Guid userId, DateOnly date, CancellationToken cancellationToken);
}

public sealed class WorkoutLogRepository(AppDbContext db) : IWorkoutLogRepository
{
    public Task<bool> HasLoggedSetOnAsync(Guid userId, DateOnly date, CancellationToken cancellationToken) =>
        db.SetLogs.AnyAsync(
            l => l.UserId == userId
                && l.DeletedAt == null
                && db.WorkoutSessions.Any(s => s.Id == l.WorkoutSessionId && s.UserId == userId && s.Date == date),
            cancellationToken);
}
