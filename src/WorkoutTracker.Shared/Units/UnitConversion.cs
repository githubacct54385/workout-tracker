using System.Globalization;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Shared.Units;

/// <summary>
/// Converts between the stored units (pounds and miles) and the units a user
/// chose to see. Values are stored exactly; only what is shown is rounded.
/// </summary>
public static class UnitConversion
{
    /// <summary>Kilograms in one pound, exact by definition.</summary>
    public const decimal KilogramsPerPound = 0.45359237m;

    /// <summary>Kilometers in one mile, exact by definition.</summary>
    public const decimal KilometersPerMile = 1.609344m;

    /// <summary>Decimal places shown for weights, for example 61.2 kg.</summary>
    public const int WeightDecimals = 1;

    /// <summary>Decimal places shown for distances, for example 5.03 km.</summary>
    public const int DistanceDecimals = 2;

    /// <summary>A stored weight in pounds, converted and rounded for display.</summary>
    public static decimal ToDisplayWeight(decimal pounds, WeightUnit unit) =>
        Round(unit == WeightUnit.Kg ? pounds * KilogramsPerPound : pounds, WeightDecimals);

    /// <summary>A weight the user entered, converted to pounds with no rounding.</summary>
    public static decimal ToStoredPounds(decimal value, WeightUnit unit) =>
        unit == WeightUnit.Kg ? value / KilogramsPerPound : value;

    /// <summary>
    /// The pounds to store when the user edits a weight that was shown to them.
    /// If they left the shown value alone, the original is kept, so saving a
    /// form in kg doesn't turn 135 lb into 134.9 lb.
    /// </summary>
    public static decimal ToStoredPounds(decimal value, WeightUnit unit, decimal originalPounds) =>
        value == ToDisplayWeight(originalPounds, unit) ? originalPounds : ToStoredPounds(value, unit);

    /// <summary>A stored distance in miles, converted and rounded for display.</summary>
    public static decimal ToDisplayDistance(decimal miles, DistanceUnit unit) =>
        Round(unit == DistanceUnit.Km ? miles * KilometersPerMile : miles, DistanceDecimals);

    /// <summary>A distance the user entered, converted to miles with no rounding.</summary>
    public static decimal ToStoredMiles(decimal value, DistanceUnit unit) =>
        unit == DistanceUnit.Km ? value / KilometersPerMile : value;

    /// <summary>
    /// The miles to store when the user edits a distance that was shown to them.
    /// If they left the shown value alone, the original is kept.
    /// </summary>
    public static decimal ToStoredMiles(decimal value, DistanceUnit unit, decimal originalMiles) =>
        value == ToDisplayDistance(originalMiles, unit) ? originalMiles : ToStoredMiles(value, unit);

    /// <summary>Short label for a weight unit: "lb" or "kg".</summary>
    public static string Label(WeightUnit unit) => unit == WeightUnit.Kg ? "kg" : "lb";

    /// <summary>Short label for a distance unit: "mi" or "km".</summary>
    public static string Label(DistanceUnit unit) => unit == DistanceUnit.Km ? "km" : "mi";

    /// <summary>A stored weight as text in the user's unit, for example "61.2 kg".</summary>
    public static string FormatWeight(decimal pounds, WeightUnit unit) =>
        Format(ToDisplayWeight(pounds, unit), WeightDecimals, Label(unit));

    /// <summary>A stored distance as text in the user's unit, for example "5.03 km".</summary>
    public static string FormatDistance(decimal miles, DistanceUnit unit) =>
        Format(ToDisplayDistance(miles, unit), DistanceDecimals, Label(unit));

    private static decimal Round(decimal value, int decimals) =>
        Math.Round(value, decimals, MidpointRounding.AwayFromZero);

    // Trailing zeros are dropped: "100 kg", not "100.0 kg".
    private static string Format(decimal value, int decimals, string label) =>
        value.ToString("0." + new string('#', decimals), CultureInfo.InvariantCulture) + " " + label;
}
