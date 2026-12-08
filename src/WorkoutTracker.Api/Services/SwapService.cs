using WorkoutTracker.Api.Repositories;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Services;

/// <summary>How a swap request ended.</summary>
public enum SwapOutcome
{
    Ok,

    /// <summary>Not on today's workout, or not one of the choices.</summary>
    NotAvailable,

    /// <summary>The plan used from now on has no place to put it; nothing was changed.</summary>
    CannotChangePlan,
}

/// <summary>
/// Swaps an exercise on the signed-in user's workout for today, and from now on
/// when asked (see <see cref="PlanEditService"/>). Rules only: the choices are the approved strength
/// exercises with the same main muscle that aren't already on today's workout.
/// </summary>
public sealed class SwapService(
    IWorkoutPlanRepository plans,
    IExerciseRepository exercises,
    IExerciseSwapRepository swaps,
    PlanEditService edits,
    ICurrentUser currentUser,
    IUserClock clock)
{
    /// <summary>True when <paramref name="candidate"/> may be done in place of the planned exercise.</summary>
    public static bool CanReplace(Exercise planned, Exercise candidate) =>
        candidate.Id == planned.Id
        || (candidate.Status == ExerciseStatus.Approved
            && candidate.Kind == planned.Kind
            && candidate.MuscleGroup == planned.MuscleGroup);

    /// <summary>What can take this exercise's place today; null when it isn't on today's workout.</summary>
    public async Task<IReadOnlyList<SwapOptionDto>?> GetOptionsAsync(
        Guid plannedExerciseId, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var today = clock.Today;
        var plan = await plans.GetForDateAsync(userId, today, cancellationToken);
        var day = plan?.Days.FirstOrDefault(d => d.DayOfWeek == today.DayOfWeek);
        var planned = day?.Exercises.FirstOrDefault(e => e.Id == plannedExerciseId);
        if (day is null || planned is null)
        {
            return null;
        }

        var swapped = await swaps.GetOnAsync(userId, today, cancellationToken);
        var onToday = day.Exercises.Select(e => swapped.GetValueOrDefault(e.Id, e.ExerciseId)).ToHashSet();
        var original = (await exercises.GetByIdsAsync([planned.ExerciseId], cancellationToken)).Single();
        return
        [
            .. (await exercises.GetApprovedAsync(cancellationToken))
                .Where(e => CanReplace(original, e) && !onToday.Contains(e.Id))
                .OrderByDescending(e => e.Id == original.Id)
                .Select(e => new SwapOptionDto(
                    e.Id, e.Name, [.. e.Equipment.Select(x => x.Equipment).Order()], e.Id == original.Id)),
        ];
    }

    /// <summary>Swaps the exercise for today, and with <paramref name="fromNowOn"/> on the plan too.</summary>
    public async Task<SwapOutcome> SwapAsync(
        Guid plannedExerciseId, Guid exerciseId, bool fromNowOn, CancellationToken cancellationToken)
    {
        var options = await GetOptionsAsync(plannedExerciseId, cancellationToken);
        if (options?.FirstOrDefault(o => o.ExerciseId == exerciseId) is not { } option)
        {
            return SwapOutcome.NotAvailable;
        }

        var userId = currentUser.Id;
        var today = clock.Today;
        if (fromNowOn)
        {
            var current = (await plans.GetForDateAsync(userId, today, cancellationToken))!
                .Days.SelectMany(d => d.Exercises).Single(e => e.Id == plannedExerciseId);
            var swapped = (await swaps.GetOnAsync(userId, today, cancellationToken))
                .GetValueOrDefault(plannedExerciseId, current.ExerciseId);

            // The plan used from now on can be a newer copy than today's, so the
            // place is found by what it holds: the planned exercise, or today's swap.
            var open = await plans.GetOpenAsync(userId, cancellationToken);
            var day = open?.Days.FirstOrDefault(d => d.DayOfWeek == today.DayOfWeek);
            var slot = day?.Exercises.FirstOrDefault(e => e.Id == plannedExerciseId)
                ?? day?.Exercises.FirstOrDefault(e => e.ExerciseId == current.ExerciseId)
                ?? day?.Exercises.FirstOrDefault(e => e.ExerciseId == swapped);
            if (open is null || day is null || slot is null
                || day.Exercises.Any(e => e.Id != slot.Id && e.ExerciseId == exerciseId))
            {
                return SwapOutcome.CannotChangePlan;
            }

            if (slot.ExerciseId != exerciseId
                && (await edits.ReplaceAsync(open, slot.Id, exerciseId, cancellationToken)).Plan!.StartsOn <= today)
            {
                // The edited plan applies today, so no swap is needed.
                return SwapOutcome.Ok;
            }
        }

        // Going back to the planned exercise just removes the swap.
        await swaps.SetAsync(
            userId, today, plannedExerciseId, option.IsPlanned ? null : exerciseId, cancellationToken);
        return SwapOutcome.Ok;
    }
}
