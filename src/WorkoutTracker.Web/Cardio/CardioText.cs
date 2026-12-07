using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;
using WorkoutTracker.Shared.Units;

namespace WorkoutTracker.Web.Cardio;

public static class CardioText
{
    /// <summary>"Running · 30 min · 3.1 mi".</summary>
    public static string Describe(CardioEntryDto entry, DistanceUnit unit)
    {
        var text = $"{entry.Type} · {entry.DurationMinutes} min";
        return entry.DistanceMiles is { } miles ? $"{text} · {UnitConversion.FormatDistance(miles, unit)}" : text;
    }
}
