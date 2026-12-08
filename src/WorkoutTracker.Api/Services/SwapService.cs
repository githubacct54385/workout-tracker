using WorkoutTracker.Api.Repositories;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Services;

/// <summary>
/// Swaps an exercise on the signed-in user's workout for today, without
/// changing their plan. Rules only: the choices are the approved strength
/// exercises with the same main muscle that aren't already on today's workout.
/// </summary>
public sealed class SwapService(
    IWorkoutPlanRepository plans,
    IExerciseRepository exercises,
    IExerciseSwapRepository swaps,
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

    /// <summary>Swaps the exercise for today. False when it isn't one of the choices.</summary>
    public async Task<bool> SwapAsync(Guid plannedExerciseId, Guid exerciseId, CancellationToken cancellationToken)
    {
        var options = await GetOptionsAsync(plannedExerciseId, cancellationToken);
        if (options?.FirstOrDefault(o => o.ExerciseId == exerciseId) is not { } option)
        {
            return false;
        }

        // Going back to the planned exercise just removes the swap.
        await swaps.SetAsync(
            currentUser.Id, clock.Today, plannedExerciseId, option.IsPlanned ? null : exerciseId, cancellationToken);
        return true;
    }
}
