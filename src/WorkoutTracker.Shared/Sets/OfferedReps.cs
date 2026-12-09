using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Shared.Sets;

/// <summary>The reps filled in for the next set of an exercise: the user's own number (#106).</summary>
public static class OfferedReps
{
    /// <summary>
    /// Last time's reps are followed set by set for as long as today's sets
    /// match them; a different number logged today is kept for the sets after
    /// it, as is the last one past last time's set count.
    /// </summary>
    /// <param name="today">The exercise's sets logged today, in order.</param>
    /// <param name="lastTime">Its sets from the most recent earlier session; empty when there is none.</param>
    /// <param name="planReps">The top of the plan's rep range.</param>
    /// <param name="weightLb">The weight offered for the next set; null for bodyweight.</param>
    /// <param name="pickedWeightLb">The weight picked on the weight suggestion, if any.</param>
    /// <param name="pickedReps">For bodyweight, the reps per set picked on the suggestion, if any.</param>
    public static int For(
        IReadOnlyList<LoggedSetDto> today,
        IReadOnlyList<LoggedSetDto> lastTime,
        int planReps,
        decimal? weightLb = null,
        decimal? pickedWeightLb = null,
        int? pickedReps = null)
    {
        // Going up in weight starts again from the plan's reps.
        var lastWeight = lastTime.LastOrDefault(s => s.WeightLb is not null)?.WeightLb;
        var wentUp = weightLb > lastWeight || pickedWeightLb > lastWeight;

        if (today.Count == 0)
        {
            return pickedReps ?? (wentUp || lastTime.Count == 0 ? planReps : lastTime[0].Reps);
        }

        var logged = today[^1].Reps;
        var followsLastTime = !wentUp
            && pickedReps is null
            && today.Count < lastTime.Count
            && logged == lastTime[today.Count - 1].Reps;
        return followsLastTime ? lastTime[today.Count].Reps : logged;
    }
}
