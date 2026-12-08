using WorkoutTracker.Api.Repositories;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Services;

/// <summary>How a set request ended.</summary>
public enum SetOutcome
{
    /// <summary>A new set was logged.</summary>
    Created,

    /// <summary>The request worked; for a repeated log request, the set was already logged.</summary>
    Ok,

    /// <summary>The reps or weight are not accepted; see <see cref="SetResult.Error"/>.</summary>
    Invalid,

    /// <summary>The user has no such set, or the exercise is not on today's workout.</summary>
    NotFound,

    /// <summary>Another user's set already has this ID.</summary>
    Conflict,
}

/// <summary>The result of a set request.</summary>
public sealed record SetResult(SetOutcome Outcome, SetLogDto? Set, string? Error)
{
    public static SetResult With(SetOutcome outcome, SetLogDto set) => new(outcome, set, null);

    public static SetResult Fail(SetOutcome outcome, string error) => new(outcome, null, error);
}

/// <summary>
/// Logs, edits, deletes and reads the signed-in user's sets, and nobody
/// else's. "Today" is the user's local date from <see cref="IUserClock"/>.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>A set is logged for an exercise on today's workout. The first set of
/// the day creates the day's session; later sets join it.</item>
/// <item>The client makes each set's ID, so logging the same set again returns
/// the set already logged instead of adding a second one.</item>
/// <item><see cref="SetLog.WasAdjusted"/> follows <see cref="SetRules.IsAdjusted"/>,
/// and is worked out again when a set is edited.</item>
/// <item>Deleting a set keeps its row and sets <see cref="SetLog.DeletedAt"/>.</item>
/// </list>
/// </remarks>
public sealed class SetLogService(
    IWorkoutPlanRepository plans,
    IExerciseRepository exercises,
    IWorkoutLogRepository workoutLog,
    IExerciseSwapRepository swaps,
    ICurrentUser currentUser,
    IUserClock clock,
    TimeProvider timeProvider)
{
    private const string NoSuchSet = "That set doesn't exist.";

    /// <summary>Logs a set of an exercise on today's workout.</summary>
    public async Task<SetResult> LogAsync(LogSetRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        if (request.Id == Guid.Empty)
        {
            return SetResult.Fail(SetOutcome.Invalid, "The set needs an ID.");
        }

        if (await AlreadyLoggedAsync(userId, request.Id, cancellationToken) is { } repeat)
        {
            return repeat;
        }

        var today = clock.Today;
        var plan = await plans.GetForDateAsync(userId, today, cancellationToken);
        var day = plan?.Days.FirstOrDefault(d => d.DayOfWeek == today.DayOfWeek);
        var planned = day?.Exercises.FirstOrDefault(e => e.Id == request.PlannedExerciseId);
        var exercise = planned is null
            ? null
            : await DoneExerciseAsync(
                exercises,
                planned,
                request.ExerciseId
                    ?? (await swaps.GetOnAsync(userId, today, cancellationToken)).GetValueOrDefault(planned.Id, planned.ExerciseId),
                cancellationToken);
        if (plan is null || day is null || planned is null || exercise is null)
        {
            return SetResult.Fail(
                SetOutcome.NotFound,
                "That exercise isn't on today's workout. Reload the page to see today's workout.");
        }

        if (SetRules.Validate(request.Reps, request.WeightLb, SetRules.IsBodyweight(exercise)) is { } error)
        {
            return SetResult.Fail(SetOutcome.Invalid, error);
        }

        var now = timeProvider.GetUtcNow();
        var sessionId = await workoutLog.GetOrCreateSessionAsync(userId, today, day.Id, now, cancellationToken);
        var set = new SetLog
        {
            Id = request.Id,
            UserId = userId,
            WorkoutSessionId = sessionId,
            ExerciseId = exercise.Id,
            PlannedExerciseId = planned.Id,
            SetNumber = await workoutLog.NextSetNumberAsync(userId, sessionId, exercise.Id, cancellationToken),
            Reps = request.Reps,
            WeightLb = request.WeightLb,
            WasAdjusted = SetRules.IsAdjusted(
                request.Reps, request.WeightLb, SetRules.PrescribedReps(plan.Focus, planned.Reps),
                exercise.Id == planned.ExerciseId ? planned.WeightLb : null),
            CompletedAt = now,
            UpdatedAt = now,
        };

        if (!await workoutLog.TryAddSetAsync(set, cancellationToken))
        {
            // The same set arrived twice at once and the other copy was saved first.
            return await AlreadyLoggedAsync(userId, request.Id, cancellationToken)
                ?? throw new InvalidOperationException("The set could not be saved or found.");
        }

        return SetResult.With(SetOutcome.Created, ToDto(set, today));
    }

    /// <summary>
    /// The exercise a set was done with: the planned one, or one that may
    /// replace it (<see cref="SwapService.CanReplace"/>); null otherwise.
    /// </summary>
    internal static async Task<Exercise?> DoneExerciseAsync(
        IExerciseRepository exercises, PlannedExercise planned, Guid exerciseId, CancellationToken cancellationToken)
    {
        var found = await exercises.GetByIdsAsync([planned.ExerciseId, exerciseId], cancellationToken);
        var original = found.SingleOrDefault(e => e.Id == planned.ExerciseId);
        var done = found.SingleOrDefault(e => e.Id == exerciseId);
        return original is not null && done is not null && SwapService.CanReplace(original, done) ? done : null;
    }

    /// <summary>Changes a set's reps and weight. A deleted set can't be edited.</summary>
    public async Task<SetResult> EditAsync(Guid setId, EditSetRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var found = await workoutLog.GetSetForUpdateAsync(userId, setId, cancellationToken);
        if (found is not { Set.DeletedAt: null })
        {
            return SetResult.Fail(SetOutcome.NotFound, NoSuchSet);
        }

        var set = found.Set;
        var exercise = (await exercises.GetByIdsAsync([set.ExerciseId], cancellationToken)).Single();
        if (SetRules.Validate(request.Reps, request.WeightLb, SetRules.IsBodyweight(exercise)) is { } error)
        {
            return SetResult.Fail(SetOutcome.Invalid, error);
        }

        var planned = set.PlannedExerciseId is { } plannedId
            ? await plans.GetPlannedExerciseAsync(userId, plannedId, cancellationToken)
            : null;
        set.WasAdjusted = planned is null
            ? set.WasAdjusted || request.Reps != set.Reps || request.WeightLb != set.WeightLb
            : SetRules.IsAdjusted(
                request.Reps,
                request.WeightLb,
                SetRules.PrescribedReps(planned.Focus, planned.Exercise.Reps),
                set.ExerciseId == planned.Exercise.ExerciseId ? planned.Exercise.WeightLb : null);
        set.Reps = request.Reps;
        set.WeightLb = request.WeightLb;
        set.UpdatedAt = timeProvider.GetUtcNow();
        await workoutLog.SaveChangesAsync(cancellationToken);

        return SetResult.With(SetOutcome.Ok, ToDto(set, found.Date));
    }

    /// <summary>Deletes a set, keeping its row. Deleting it again changes nothing.</summary>
    public async Task<SetResult> DeleteAsync(Guid setId, CancellationToken cancellationToken)
    {
        var found = await workoutLog.GetSetForUpdateAsync(currentUser.Id, setId, cancellationToken);
        if (found is null)
        {
            return SetResult.Fail(SetOutcome.NotFound, NoSuchSet);
        }

        if (found.Set.DeletedAt is null)
        {
            var now = timeProvider.GetUtcNow();
            found.Set.DeletedAt = now;
            found.Set.UpdatedAt = now;
            await workoutLog.SaveChangesAsync(cancellationToken);
        }

        return SetResult.With(SetOutcome.Ok, ToDto(found.Set, found.Date));
    }

    /// <summary>One of the user's sets, deleted or not; null when they have no such set.</summary>
    public async Task<SetLogDto?> GetAsync(Guid setId, CancellationToken cancellationToken) =>
        await workoutLog.GetSetForUpdateAsync(currentUser.Id, setId, cancellationToken) is { } found
            ? ToDto(found.Set, found.Date)
            : null;

    /// <summary>The user's sets (not deleted) in their session on a date, by exercise and set number.</summary>
    public async Task<IReadOnlyList<SetLogDto>> GetOnDateAsync(DateOnly date, CancellationToken cancellationToken) =>
        [.. (await workoutLog.GetSetsOnAsync(currentUser.Id, date, cancellationToken)).Select(s => ToDto(s, date))];

    /// <summary>
    /// For a log request whose set ID is taken: the user's own set (the
    /// request was sent before), or a conflict when another user has it.
    /// Null when the ID is free.
    /// </summary>
    private async Task<SetResult?> AlreadyLoggedAsync(Guid userId, Guid setId, CancellationToken cancellationToken)
    {
        // Existence first: a set is never removed and never changes owner, so
        // once it exists the ownership check below can't race with its insert.
        if (!await workoutLog.SetExistsAsync(setId, cancellationToken))
        {
            return null;
        }

        return await workoutLog.GetSetForUpdateAsync(userId, setId, cancellationToken) is { } mine
            ? SetResult.With(SetOutcome.Ok, ToDto(mine.Set, mine.Date))
            : SetResult.Fail(SetOutcome.Conflict, "A set with this ID already exists. Try again.");
    }

    private static SetLogDto ToDto(SetLog set, DateOnly date) => new(
        set.Id,
        date,
        set.ExerciseId,
        set.PlannedExerciseId,
        set.SetNumber,
        set.Reps,
        set.WeightLb,
        set.WasAdjusted,
        set.CompletedAt,
        set.DeletedAt);
}
