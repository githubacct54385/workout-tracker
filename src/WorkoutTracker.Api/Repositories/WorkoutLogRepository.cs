using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Api.Data;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Repositories;

/// <summary>
/// Reads a user's logged workouts (sessions and sets). Every method takes the
/// owner's user ID and only reads that user's records.
/// </summary>
public interface IWorkoutLogRepository
{
    /// <summary>True when the user has at least one set (not deleted) in their session on a date.</summary>
    Task<bool> HasLoggedSetOnAsync(Guid userId, DateOnly date, CancellationToken cancellationToken);

    /// <summary>The user's sets (not deleted) in their session on a date, by exercise and set number.</summary>
    Task<List<SetLog>> GetSetsOnAsync(Guid userId, DateOnly date, CancellationToken cancellationToken);

    /// <summary>
    /// For each of these exercises, the sets (not deleted) from the user's most
    /// recent session before a date that has a set of it. Exercises the user
    /// has never done before that date are left out.
    /// </summary>
    Task<List<PastSets>> GetLastTimeAsync(
        Guid userId, IReadOnlyCollection<Guid> exerciseIds, DateOnly before, CancellationToken cancellationToken);
}

/// <summary>The sets of one exercise in one past session.</summary>
public sealed record PastSets(Guid ExerciseId, DateOnly Date, IReadOnlyList<SetLog> Sets);

public sealed class WorkoutLogRepository(AppDbContext db) : IWorkoutLogRepository
{
    public Task<bool> HasLoggedSetOnAsync(Guid userId, DateOnly date, CancellationToken cancellationToken) =>
        db.SetLogs.AnyAsync(
            l => l.UserId == userId
                && l.DeletedAt == null
                && db.WorkoutSessions.Any(s => s.Id == l.WorkoutSessionId && s.UserId == userId && s.Date == date),
            cancellationToken);

    public Task<List<SetLog>> GetSetsOnAsync(Guid userId, DateOnly date, CancellationToken cancellationToken) =>
        SetsWithDate(userId)
            .Where(x => x.Date == date)
            .Select(x => x.Set)
            .OrderBy(l => l.ExerciseId)
            .ThenBy(l => l.SetNumber)
            .ToListAsync(cancellationToken);

    public async Task<List<PastSets>> GetLastTimeAsync(
        Guid userId, IReadOnlyCollection<Guid> exerciseIds, DateOnly before, CancellationToken cancellationToken)
    {
        if (exerciseIds.Count == 0)
        {
            return [];
        }

        var earlier = SetsWithDate(userId)
            .Where(x => x.Date < before && exerciseIds.Contains(x.Set.ExerciseId));

        var latest = await earlier
            .GroupBy(x => x.Set.ExerciseId)
            .Select(g => new { ExerciseId = g.Key, Date = g.Max(x => x.Date) })
            .ToListAsync(cancellationToken);
        if (latest.Count == 0)
        {
            return [];
        }

        var dates = latest.Select(l => l.Date).Distinct().ToList();
        var candidates = await earlier
            .Where(x => dates.Contains(x.Date))
            .ToListAsync(cancellationToken);

        return
        [
            .. latest.Select(l => new PastSets(
                l.ExerciseId,
                l.Date,
                [
                    .. candidates
                        .Where(x => x.Set.ExerciseId == l.ExerciseId && x.Date == l.Date)
                        .Select(x => x.Set)
                        .OrderBy(s => s.SetNumber),
                ])),
        ];
    }

    /// <summary>The user's sets that are not deleted, each with its session's date. Not tracked.</summary>
    private IQueryable<SetWithDate> SetsWithDate(Guid userId) =>
        from set in db.SetLogs.AsNoTracking()
        join session in db.WorkoutSessions on set.WorkoutSessionId equals session.Id
        where set.UserId == userId && session.UserId == userId && set.DeletedAt == null
        select new SetWithDate { Set = set, Date = session.Date };

    // Member-init (not a constructor) so EF Core can keep filtering on it.
    private sealed class SetWithDate
    {
        public required SetLog Set { get; init; }

        public DateOnly Date { get; init; }
    }
}
