namespace WorkoutTracker.Api.Services;

/// <summary>
/// The fixed rules for the streak (#23):
/// <list type="bullet">
/// <item>A day with at least one logged set or cardio entry counts one, whether or not it was a training day.</item>
/// <item>A rest day with nothing logged neither counts nor breaks the streak.</item>
/// <item>An earlier training day with nothing logged (a missed day) breaks it.</item>
/// <item>Today never breaks it: there is still time to train.</item>
/// </list>
/// </summary>
public static class StreakRules
{
    /// <summary>The current streak in days.</summary>
    /// <param name="today">The user's today.</param>
    /// <param name="activeDates">The days with a set or cardio logged.</param>
    /// <param name="isTrainingDay">Whether the plan that applied on a date trained on it.</param>
    public static int Count(DateOnly today, IReadOnlySet<DateOnly> activeDates, Func<DateOnly, bool> isTrainingDay)
    {
        ArgumentNullException.ThrowIfNull(activeDates);
        ArgumentNullException.ThrowIfNull(isTrainingDay);
        if (activeDates.Count == 0)
        {
            return 0;
        }

        var count = activeDates.Contains(today) ? 1 : 0;
        var earliest = activeDates.Min();
        for (var date = today.AddDays(-1); date >= earliest; date = date.AddDays(-1))
        {
            if (activeDates.Contains(date))
            {
                count++;
            }
            else if (isTrainingDay(date))
            {
                break;
            }
        }

        return count;
    }
}
