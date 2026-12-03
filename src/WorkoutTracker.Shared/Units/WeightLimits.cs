using System.Globalization;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Shared.Units;

/// <summary>
/// The limits for a weight the user types in their own unit, for example with
/// "Other…" on a weight suggestion. The one limit is <see cref="SetLimits.MaxWeightLb"/>,
/// the same as for a logged set, so a weight accepted here is always accepted by the API.
/// </summary>
public static class WeightLimits
{
    /// <summary>
    /// The heaviest weight that can be typed in a unit: 2,000 lb, or 907.1 kg
    /// (2,000 lb rounded down to one decimal, so it still fits the limit in pounds).
    /// </summary>
    public static decimal MaxShown(WeightUnit unit) =>
        unit == WeightUnit.Kg
            ? Math.Floor(SetLimits.MaxWeightLb * UnitConversion.KilogramsPerPound * 10m) / 10m
            : SetLimits.MaxWeightLb;

    /// <summary>
    /// Why a weight typed in <paramref name="unit"/> can't be used, or null
    /// when it can: it must be more than 0 and, in pounds, at most the limit.
    /// </summary>
    public static string? Validate(decimal shown, WeightUnit unit) =>
        shown <= 0 || UnitConversion.ToStoredPounds(shown, unit) > SetLimits.MaxWeightLb
            ? string.Create(
                CultureInfo.InvariantCulture,
                $"Enter a weight more than 0 and at most {MaxShown(unit):#,0.#} {UnitConversion.Label(unit)}.")
            : null;

    /// <summary>Why reps per set can't be used, or null when they can: 1 to <see cref="SetLimits.MaxReps"/>.</summary>
    public static string? ValidateReps(int reps) =>
        reps is < 1 or > SetLimits.MaxReps
            ? string.Create(CultureInfo.InvariantCulture, $"Enter reps between 1 and {SetLimits.MaxReps}.")
            : null;
}
