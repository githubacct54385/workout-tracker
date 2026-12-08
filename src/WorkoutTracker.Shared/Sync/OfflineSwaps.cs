using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Shared.Sync;

/// <summary>A swap for one day, saved on the device and not yet on the server.</summary>
public sealed record PendingSwap(DateOnly Date, Guid PlannedExerciseId, Guid ExerciseId);

/// <summary>The rules for swaps made while offline.</summary>
public static class OfflineSwaps
{
    /// <summary>Today's workout as it will look once the queued swaps are synced. Apply these before queued sets.</summary>
    public static TodayDto Apply(TodayDto today, IReadOnlyList<PendingSwap> swaps)
    {
        foreach (var swap in swaps.Where(s => s.Date == today.Date))
        {
            today = Apply(today, swap);
        }

        return today;
    }

    private static TodayDto Apply(TodayDto today, PendingSwap swap)
    {
        var current = today.Exercises.FirstOrDefault(e => e.PlannedExerciseId == swap.PlannedExerciseId);
        var picked = current?.Swaps?.FirstOrDefault(o => o.ExerciseId == swap.ExerciseId);
        if (current is null || picked is null)
        {
            return today;
        }

        // Sets already done in this place count toward its target, so fewer are left.
        var total = current.Sets + current.EarlierSets;
        var earlier = Math.Min(total, current.EarlierSets + current.LoggedSets.Count);

        // The one being replaced can be picked again. It is the planned one unless the planned one is still on offer.
        var replaced = new SwapOptionDto(
            current.ExerciseId,
            current.Name,
            current.Equipment,
            !current.Swaps!.Any(o => o.IsPlanned),
            current.HelperMuscles,
            current.WeightLb,
            current.LastTime);

        var swapped = current with
        {
            ExerciseId = picked.ExerciseId,
            Name = picked.Name,
            Equipment = picked.Equipment,
            HelperMuscles = picked.HelperMuscles ?? [],
            WeightLb = picked.WeightLb,
            LastTime = picked.LastTime,
            Sets = total - earlier,
            EarlierSets = earlier,
            EarlierName = current.LoggedSets.Count == 0
                ? current.EarlierName
                : current.EarlierName is null ? current.Name : $"{current.EarlierName}, {current.Name}",
            LoggedSets = [],
            Suggestion = null,
            MissedRepsLastTime = false,
            IsDone = total == earlier,
        };

        return today with
        {
            Exercises =
            [
                .. today.Exercises.Select(e => e.PlannedExerciseId == swap.PlannedExerciseId
                    ? swapped with { Swaps = [replaced, .. current.Swaps!.Where(o => o.ExerciseId != picked.ExerciseId)] }
                    : e with { Swaps = e.Swaps?.Where(o => o.ExerciseId != picked.ExerciseId).ToList() }),
            ],
        };
    }
}
