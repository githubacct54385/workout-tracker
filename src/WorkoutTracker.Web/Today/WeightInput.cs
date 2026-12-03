using System.Globalization;
using WorkoutTracker.Shared.Models;
using WorkoutTracker.Shared.Units;

namespace WorkoutTracker.Web.Today;

/// <summary>Weights as they go into and come out of a weight field, in the user's unit.</summary>
public static class WeightInput
{
    /// <summary>
    /// A stored weight as the field shows it: converted, rounded and without
    /// trailing zeros ("20", not "20.0").
    /// </summary>
    public static decimal Shown(decimal pounds, WeightUnit unit) =>
        decimal.Parse(
            UnitConversion.ToDisplayWeight(pounds, unit).ToString("0.#", CultureInfo.InvariantCulture),
            CultureInfo.InvariantCulture);

    /// <summary>
    /// The pounds to send for what the field holds. When the user left the
    /// shown weight alone, the original pounds are kept exactly, so nothing drifts.
    /// </summary>
    public static decimal ToPounds(decimal shown, WeightUnit unit, decimal? originalPounds) =>
        originalPounds is { } original
            ? UnitConversion.ToStoredPounds(shown, unit, original)
            : UnitConversion.ToStoredPounds(shown, unit);
}
