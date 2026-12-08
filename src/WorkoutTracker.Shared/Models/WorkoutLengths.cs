namespace WorkoutTracker.Shared.Models;

/// <summary>How long a workout can be: the choices offered when making a plan.</summary>
public static class WorkoutLengths
{
    /// <summary>The choice selected until the user picks another.</summary>
    public const int DefaultMinutes = 45;

    public static IReadOnlyList<int> Minutes { get; } = [15, 30, 45, 60, 90, 120];
}
