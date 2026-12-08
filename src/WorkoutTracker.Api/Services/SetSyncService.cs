using WorkoutTracker.Api.Repositories;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;
using WorkoutTracker.Shared.Sync;

namespace WorkoutTracker.Api.Services;

/// <summary>
/// Saves the sets a device logged, changed or deleted while offline, for the
/// signed-in user only.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>The most recent save wins. A device clock that runs ahead is capped at
/// the server's time.</item>
/// <item>A new set joins the day's session, which is made if needed, so two
/// devices share one session per day.</item>
/// <item>Dates from <see cref="MaxAgeDays"/> days ago to tomorrow are accepted.</item>
/// </list>
/// </remarks>
public sealed class SetSyncService(
    IWorkoutPlanRepository plans,
    IExerciseRepository exercises,
    IWorkoutLogRepository workoutLog,
    IExerciseSwapRepository swaps,
    ICurrentUser currentUser,
    IUserClock clock,
    TimeProvider timeProvider)
{
    /// <summary>The oldest workout that can still be synced.</summary>
    public const int MaxAgeDays = 30;

    public async Task<SyncSetsResponse> SyncAsync(SyncSetsRequest request, CancellationToken cancellationToken)
    {
        var results = new List<SyncSetResult>();
        foreach (var save in request.Sets.OrderBy(s => s.CompletedAt))
        {
            results.Add(await SaveAsync(currentUser.Id, save, cancellationToken));
        }

        return new SyncSetsResponse(results);
    }

    private async Task<SyncSetResult> SaveAsync(Guid userId, SyncSetDto save, CancellationToken cancellationToken)
    {
        SyncSetResult Result(SyncStatus status, string? error = null) => new(save.Id, status, error);

        var now = timeProvider.GetUtcNow();
        var updatedAt = save.UpdatedAt > now ? now : save.UpdatedAt.ToUniversalTime();

        // Existence first, as in SetLogService: a set never changes owner.
        var exists = await workoutLog.SetExistsAsync(save.Id, cancellationToken);
        var found = exists ? await workoutLog.GetSetForUpdateAsync(userId, save.Id, cancellationToken) : null;
        if (save.Id == Guid.Empty || (exists && found is null))
        {
            return Result(SyncStatus.Rejected, "That set can't be saved.");
        }

        if (found is not null)
        {
            var set = found.Set;
            if (!OfflineSets.Wins(updatedAt, set.UpdatedAt))
            {
                return Result(SyncStatus.Ignored);
            }

            if (save.DeletedAt is not null)
            {
                set.DeletedAt = updatedAt;
            }
            else
            {
                var current = (await exercises.GetByIdsAsync([set.ExerciseId], cancellationToken)).Single();
                if (SetRules.Validate(save.Reps, save.WeightLb, SetRules.IsBodyweight(current)) is { } invalid)
                {
                    return Result(SyncStatus.Rejected, invalid);
                }

                set.WasAdjusted = set.WasAdjusted || set.Reps != save.Reps || set.WeightLb != save.WeightLb;
                set.Reps = save.Reps;
                set.WeightLb = save.WeightLb;
                set.DeletedAt = null;
            }

            set.UpdatedAt = updatedAt;
            await workoutLog.SaveChangesAsync(cancellationToken);
            return Result(SyncStatus.Saved);
        }

        // A change or delete of a set that never reached the server has nothing to act on.
        if (save.PlannedExerciseId == Guid.Empty)
        {
            return Result(SyncStatus.Rejected, "That set doesn't exist.");
        }

        if (save.Date < clock.Today.AddDays(-MaxAgeDays) || save.Date > clock.Today.AddDays(1))
        {
            return Result(SyncStatus.Rejected, "That workout is too old to sync.");
        }

        var planned = await plans.GetPlannedExerciseAsync(userId, save.PlannedExerciseId, cancellationToken);
        var exercise = planned is null
            ? null
            : await SetLogService.DoneExerciseAsync(
                exercises,
                planned.Exercise,
                save.ExerciseId
                    ?? (await swaps.GetOnAsync(userId, save.Date, cancellationToken))
                        .GetValueOrDefault(planned.Exercise.Id, planned.Exercise.ExerciseId),
                cancellationToken);
        if (planned is null || exercise is null)
        {
            return Result(SyncStatus.Rejected, "That exercise isn't in your plan.");
        }

        if (SetRules.Validate(save.Reps, save.WeightLb, SetRules.IsBodyweight(exercise)) is { } error)
        {
            return Result(SyncStatus.Rejected, error);
        }

        var plan = await plans.GetForDateAsync(userId, save.Date, cancellationToken);
        var day = plan?.Days.FirstOrDefault(d => d.DayOfWeek == save.Date.DayOfWeek);
        var completedAt = save.CompletedAt > now ? now : save.CompletedAt.ToUniversalTime();
        var sessionId = await workoutLog.GetOrCreateSessionAsync(userId, save.Date, day?.Id, completedAt, cancellationToken);
        var added = await workoutLog.TryAddSetAsync(
            new SetLog
            {
                Id = save.Id,
                UserId = userId,
                WorkoutSessionId = sessionId,
                ExerciseId = exercise.Id,
                PlannedExerciseId = planned.Exercise.Id,
                SetNumber = await workoutLog.NextSetNumberAsync(userId, sessionId, exercise.Id, cancellationToken),
                Reps = save.Reps,
                WeightLb = save.WeightLb,
                WasAdjusted = SetRules.IsAdjusted(
                    save.Reps, save.WeightLb, SetRules.PrescribedReps(planned.Focus, planned.Exercise.Reps), exercise.Id == planned.Exercise.ExerciseId ? planned.Exercise.WeightLb : null),
                CompletedAt = completedAt,
                UpdatedAt = updatedAt,
                DeletedAt = save.DeletedAt is null ? null : updatedAt,
            },
            cancellationToken);
        return Result(added ? SyncStatus.Saved : SyncStatus.Ignored);
    }
}
