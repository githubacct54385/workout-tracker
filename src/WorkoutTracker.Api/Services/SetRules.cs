using WorkoutTracker.Api.Services.Planning;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Services;

/// <summary>
/// The rules for a logged set: what one click logs, when a set counts as
/// adjusted, and which reps and weights are accepted.
/// </summary>
public static class SetRules
{
    /// <summary>
    /// The reps one click logs: the top of the plan's rep range (12 for a
    /// Muscle plan's 8–12), or the planned reps when they are higher.
    /// </summary>
    public static int PrescribedReps(PlanFocus focus, int plannedReps) =>
        Math.Max(plannedReps, PlanRules.RepRangeFor(focus).High);

    /// <summary>
    /// True when a set differs from the plan: its reps are not the prescribed
    /// reps, or the plan has a weight and the set's weight is different. When
    /// the plan has no weight yet, the weight the user enters is their starting
    /// weight, not an adjustment.
    /// </summary>
    public static bool IsAdjusted(int reps, decimal? weightLb, int prescribedReps, decimal? plannedWeightLb) =>
        reps != prescribedReps || (plannedWeightLb is { } planned && weightLb != planned);

    /// <summary>
    /// True for an exercise that lifts only the body: no equipment, or only a
    /// bench, squat rack or pull-up bar (<see cref="EquipmentNeeds.UsesWeight"/>).
    /// Its sets never take a weight.
    /// </summary>
    public static bool IsBodyweight(Exercise exercise) =>
        !EquipmentNeeds.UsesWeight(exercise.Equipment.Select(e => e.Equipment));

    /// <summary>
    /// Why the reps and weight can't be logged for this exercise, or null when
    /// they can. Exercises that lift only the body take no weight; the others need one.
    /// </summary>
    public static string? Validate(int reps, decimal? weightLb, bool isBodyweight)
    {
        if (reps is < 1 or > SetLimits.MaxReps)
        {
            return $"Reps must be between 1 and {SetLimits.MaxReps}.";
        }

        if (isBodyweight)
        {
            return weightLb is null ? null : "Exercises that lift only your body weight don't take a weight.";
        }

        return weightLb switch
        {
            null => "Enter a weight for this exercise.",
            <= 0 or > SetLimits.MaxWeightLb => $"The weight must be more than 0 and at most {SetLimits.MaxWeightLb:0} lb.",
            _ => null,
        };
    }
}
