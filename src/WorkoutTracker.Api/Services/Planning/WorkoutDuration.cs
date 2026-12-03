using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Services.Planning;

/// <summary>
/// The rough duration shown for a workout. The rule:
/// <c>sets × (rest between sets + about 45 seconds of work)</c>, rounded up to
/// the next 5 minutes. Rest depends on the plan's focus: Strength 3 minutes,
/// Muscle 90 seconds, General 60 seconds, Endurance 45 seconds.
/// </summary>
/// <example>A Muscle day with 20 sets: 20 × (90 + 45) s = 45 minutes.</example>
public static class WorkoutDuration
{
    /// <summary>Roughly how long one set takes to do, in seconds.</summary>
    public const int WorkSecondsPerSet = 45;

    /// <summary>The duration is rounded up to a multiple of this many minutes.</summary>
    public const int RoundToMinutes = 5;

    /// <summary>Rest between sets, in seconds, for a plan focus.</summary>
    public static int RestSecondsFor(PlanFocus focus) => focus switch
    {
        PlanFocus.Strength => 180,
        PlanFocus.Muscle => 90,
        PlanFocus.General => 60,
        PlanFocus.Endurance => 45,
        _ => throw new ArgumentOutOfRangeException(nameof(focus), focus, "Unknown plan focus."),
    };

    /// <summary>The rough duration in minutes of a workout with this many sets; 0 for none.</summary>
    public static int EstimateMinutes(PlanFocus focus, int sets)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(sets);
        var seconds = sets * (RestSecondsFor(focus) + WorkSecondsPerSet);
        var minutes = (int)Math.Ceiling(seconds / 60.0);
        return (minutes + RoundToMinutes - 1) / RoundToMinutes * RoundToMinutes;
    }
}
