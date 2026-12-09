using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Api.Data;

namespace WorkoutTracker.Api.Services;

/// <summary>
/// Everything the app holds about the signed-in user, to download (#93).
/// Weights are in pounds and distances in miles, as they are stored.
/// Every query starts from the user's own ID.
/// </summary>
public sealed class ExportService(AppDbContext db, ICurrentUser currentUser, TimeProvider time)
{
    public async Task<object> BuildAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var email = await db.Set<IdentityUser<Guid>>().Where(u => u.Id == userId).Select(u => u.Email).SingleAsync(cancellationToken);
        var names = await db.Exercises.ToDictionaryAsync(e => e.Id, e => e.Name, cancellationToken);
        var settings = await db.UserSettings.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId, cancellationToken);
        var plans = await db.WorkoutPlans.AsNoTracking()
            .Include(p => p.Days).ThenInclude(d => d.Exercises)
            .Where(p => p.UserId == userId)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
        var sessions = await db.WorkoutSessions.AsNoTracking()
            .Include(s => s.SetLogs)
            .Where(s => s.UserId == userId)
            .ToListAsync(cancellationToken);
        var cardio = await db.CardioEntries.AsNoTracking()
            .Where(c => c.UserId == userId && c.DeletedAt == null)
            .ToListAsync(cancellationToken);
        var swaps = await db.ExerciseSwaps.AsNoTracking().Where(s => s.UserId == userId).ToListAsync(cancellationToken);
        var suggestions = await db.ExerciseSubmissions.AsNoTracking()
            .Where(s => s.SubmittedByUserId == userId)
            .Join(db.Exercises, s => s.ExerciseId, e => e.Id, (s, e) => new { s, e.Name, e.Description, e.Status })
            .ToListAsync(cancellationToken);
        var plannedNames = plans.SelectMany(p => p.Days).SelectMany(d => d.Exercises)
            .ToDictionary(e => e.Id, e => names[e.ExerciseId]);

        return new
        {
            ExportedAt = time.GetUtcNow(),
            Email = email,
            WeightUnit = (settings?.WeightUnit)?.ToString(),
            DistanceUnit = (settings?.DistanceUnit)?.ToString(),
            Plans = plans.OrderBy(p => p.CreatedAt).Select(p => new
            {
                p.CreatedAt,
                p.StartsOn,
                p.EndedOn,
                Focus = p.Focus.ToString(),
                p.DaysPerWeek,
                p.MinutesPerWorkout,
                Days = p.Days.OrderBy(d => d.DayOfWeek).Select(d => new
                {
                    Day = d.DayOfWeek.ToString(),
                    d.Name,
                    Exercises = d.Exercises.OrderBy(e => e.Order)
                        .Select(e => new { Exercise = names[e.ExerciseId], e.Sets, e.Reps, e.WeightLb }),
                }),
            }),
            Workouts = sessions.OrderBy(s => s.Date)
                .Select(s => new
                {
                    s.Date,
                    Sets = s.SetLogs.Where(l => l.DeletedAt == null).OrderBy(l => l.CompletedAt)
                        .Select(l => new { Exercise = names[l.ExerciseId], l.SetNumber, l.Reps, l.WeightLb, l.CompletedAt })
                        .ToList(),
                })
                .Where(w => w.Sets.Count > 0),
            Cardio = cardio.OrderBy(c => c.Date)
                .Select(c => new { c.Date, Type = c.Type.ToString(), c.DurationMinutes, c.DistanceMiles }),
            Swaps = swaps.OrderBy(s => s.Date)
                .Select(s => new { s.Date, Planned = plannedNames.GetValueOrDefault(s.PlannedExerciseId), Did = names[s.ExerciseId] }),
            SuggestedExercises = suggestions.OrderBy(x => x.s.SubmittedAt)
                .Select(x => new { x.s.SubmittedAt, x.Name, x.Description, Status = x.Status.ToString(), x.s.ReviewNote }),
        };
    }
}
