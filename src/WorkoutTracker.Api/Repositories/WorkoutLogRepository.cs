using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Api.Data;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Repositories;

/// <summary>
/// Reads and writes a user's logged workouts (sessions and sets). Every method
/// takes the owner's user ID and only reads or changes that user's records.
/// </summary>
public interface IWorkoutLogRepository
{
    /// <summary>True when the user has at least one set (not deleted) in their session on a date.</summary>
    Task<bool> HasLoggedSetOnAsync(Guid userId, DateOnly date, CancellationToken cancellationToken);

    /// <summary>The user's sets (not deleted) in their session on a date, by exercise and set number.</summary>
    Task<List<SetLog>> GetSetsOnAsync(Guid userId, DateOnly date, CancellationToken cancellationToken);

    /// <summary>The dates from <paramref name="from"/> to <paramref name="to"/> on which the user has at least one set (not deleted).</summary>
    Task<List<DateOnly>> GetDatesWithSetsAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken);

    /// <summary>The user's sets (not deleted) from <paramref name="from"/> to <paramref name="to"/>, each with its date.</summary>
    Task<List<SetOnDate>> GetSetsBetweenAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken);

    /// <summary>
    /// For each of these exercises, the heaviest weight in pounds of the user's
    /// sets (not deleted) before a date. Exercises never done with a weight
    /// before that date are left out.
    /// </summary>
    Task<Dictionary<Guid, decimal>> GetHeaviestBeforeAsync(
        Guid userId, IReadOnlyCollection<Guid> exerciseIds, DateOnly before, CancellationToken cancellationToken);

    /// <summary>
    /// For each of these exercises, the sets (not deleted) from the user's most
    /// recent sessions before a date that have a set of it: at most
    /// <paramref name="sessionsPerExercise"/> sessions each, most recent first.
    /// Exercises the user has never done before that date are left out.
    /// </summary>
    Task<List<PastSets>> GetRecentAsync(
        Guid userId,
        IReadOnlyCollection<Guid> exerciseIds,
        DateOnly before,
        int sessionsPerExercise,
        CancellationToken cancellationToken);

    /// <summary>
    /// The user's set with this ID (deleted or not) and its session's date,
    /// tracked so changes are saved by <see cref="SaveChangesAsync"/>; null
    /// when the user has no such set.
    /// </summary>
    Task<SetOnDate?> GetSetForUpdateAsync(Guid userId, Guid setId, CancellationToken cancellationToken);

    /// <summary>True when any user has a set with this ID.</summary>
    Task<bool> SetExistsAsync(Guid setId, CancellationToken cancellationToken);

    /// <summary>
    /// The ID of the user's session on a date, creating it when there is none.
    /// Two requests that create the same day's session at once both get the
    /// one that was saved, because the database allows one session per user per day.
    /// </summary>
    Task<Guid> GetOrCreateSessionAsync(
        Guid userId, DateOnly date, Guid? planDayId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>The number for the next set of an exercise in a session: one more than the highest set not deleted.</summary>
    Task<int> NextSetNumberAsync(Guid userId, Guid sessionId, Guid exerciseId, CancellationToken cancellationToken);

    /// <summary>Saves a new set; false (and nothing saved) when a set with its ID already exists.</summary>
    Task<bool> TryAddSetAsync(SetLog set, CancellationToken cancellationToken);

    /// <summary>Saves changes to sets loaded with <see cref="GetSetForUpdateAsync"/>.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

/// <summary>A set and the date of its session.</summary>
public sealed record SetOnDate(SetLog Set, DateOnly Date);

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

    public Task<List<DateOnly>> GetDatesWithSetsAsync(
        Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        SetsWithDate(userId)
            .Where(x => x.Date >= from && x.Date <= to)
            .Select(x => x.Date)
            .Distinct()
            .ToListAsync(cancellationToken);

    public async Task<List<SetOnDate>> GetSetsBetweenAsync(
        Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var found = await SetsWithDate(userId)
            .Where(x => x.Date >= from && x.Date <= to)
            .ToListAsync(cancellationToken);
        return [.. found.Select(x => new SetOnDate(x.Set, x.Date))];
    }

    public async Task<Dictionary<Guid, decimal>> GetHeaviestBeforeAsync(
        Guid userId, IReadOnlyCollection<Guid> exerciseIds, DateOnly before, CancellationToken cancellationToken)
    {
        if (exerciseIds.Count == 0)
        {
            return [];
        }

        // SQLite can't compare decimals, so the weights are compared here.
        var weights = await SetsWithDate(userId)
            .Where(x => x.Date < before && exerciseIds.Contains(x.Set.ExerciseId) && x.Set.WeightLb != null)
            .Select(x => new { x.Set.ExerciseId, x.Set.WeightLb })
            .ToListAsync(cancellationToken);
        return weights
            .GroupBy(w => w.ExerciseId)
            .ToDictionary(g => g.Key, g => g.Max(w => w.WeightLb!.Value));
    }

    public async Task<List<PastSets>> GetRecentAsync(
        Guid userId,
        IReadOnlyCollection<Guid> exerciseIds,
        DateOnly before,
        int sessionsPerExercise,
        CancellationToken cancellationToken)
    {
        if (exerciseIds.Count == 0 || sessionsPerExercise < 1)
        {
            return [];
        }

        var earlier = SetsWithDate(userId)
            .Where(x => x.Date < before && exerciseIds.Contains(x.Set.ExerciseId));

        // Which days each exercise was done on (small: one row per exercise per day).
        var days = await earlier
            .Select(x => new { x.Set.ExerciseId, x.Date })
            .Distinct()
            .ToListAsync(cancellationToken);
        var recent = days
            .GroupBy(d => d.ExerciseId)
            .Select(g => (ExerciseId: g.Key, Dates: g.Select(d => d.Date).OrderDescending().Take(sessionsPerExercise).ToList()))
            .ToList();
        if (recent.Count == 0)
        {
            return [];
        }

        var dates = recent.SelectMany(r => r.Dates).Distinct().ToList();
        var candidates = await earlier
            .Where(x => dates.Contains(x.Date))
            .ToListAsync(cancellationToken);

        return
        [
            .. recent.SelectMany(r => r.Dates.Select(date => new PastSets(
                r.ExerciseId,
                date,
                [
                    .. candidates
                        .Where(x => x.Set.ExerciseId == r.ExerciseId && x.Date == date)
                        .Select(x => x.Set)
                        .OrderBy(s => s.SetNumber),
                ]))),
        ];
    }

    public async Task<SetOnDate?> GetSetForUpdateAsync(Guid userId, Guid setId, CancellationToken cancellationToken)
    {
        var found = await (
            from set in db.SetLogs
            join session in db.WorkoutSessions on set.WorkoutSessionId equals session.Id
            where set.Id == setId && set.UserId == userId && session.UserId == userId
            select new SetWithDate { Set = set, Date = session.Date })
            .SingleOrDefaultAsync(cancellationToken);
        return found is null ? null : new SetOnDate(found.Set, found.Date);
    }

    public Task<bool> SetExistsAsync(Guid setId, CancellationToken cancellationToken) =>
        db.SetLogs.AnyAsync(l => l.Id == setId, cancellationToken);

    public async Task<Guid> GetOrCreateSessionAsync(
        Guid userId, DateOnly date, Guid? planDayId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await FindSessionIdAsync(userId, date, cancellationToken) is { } existing)
        {
            return existing;
        }

        var session = new WorkoutSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Date = date,
            PlanDayId = planDayId,
            StartedAt = now,
        };
        db.WorkoutSessions.Add(session);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return session.Id;
        }
        catch (DbUpdateException)
        {
            // Another request (another tab) saved the day's session first.
            db.Entry(session).State = EntityState.Detached;
            return await FindSessionIdAsync(userId, date, cancellationToken) ?? throw new InvalidOperationException(
                "The day's workout session could not be saved or found.");
        }
    }

    public async Task<int> NextSetNumberAsync(Guid userId, Guid sessionId, Guid exerciseId, CancellationToken cancellationToken) =>
        (await db.SetLogs
            .Where(l => l.UserId == userId && l.WorkoutSessionId == sessionId && l.ExerciseId == exerciseId && l.DeletedAt == null)
            .MaxAsync(l => (int?)l.SetNumber, cancellationToken) ?? 0) + 1;

    public async Task<bool> TryAddSetAsync(SetLog set, CancellationToken cancellationToken)
    {
        db.SetLogs.Add(set);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            db.Entry(set).State = EntityState.Detached;

            // The same set was saved by another copy of this request.
            if (await SetExistsAsync(set.Id, cancellationToken))
            {
                return false;
            }

            throw;
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    private async Task<Guid?> FindSessionIdAsync(Guid userId, DateOnly date, CancellationToken cancellationToken) =>
        await db.WorkoutSessions
            .Where(s => s.UserId == userId && s.Date == date)
            .Select(s => (Guid?)s.Id)
            .SingleOrDefaultAsync(cancellationToken);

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
