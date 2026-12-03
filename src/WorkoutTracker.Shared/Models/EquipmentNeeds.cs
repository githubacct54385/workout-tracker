namespace WorkoutTracker.Shared.Models;

/// <summary>
/// Rules for the list of equipment an exercise needs. An empty list (or one
/// with only <see cref="Equipment.None"/>) is bodyweight.
/// </summary>
public static class EquipmentNeeds
{
    /// <summary>Items that hold or support you but add no weight to lift.</summary>
    private static readonly HashSet<Equipment> NoAddedWeight =
        [Equipment.None, Equipment.Bench, Equipment.SquatRack, Equipment.PullUpBar];

    /// <summary>True when the exercise needs no equipment at all.</summary>
    public static bool IsBodyweight(IEnumerable<Equipment> needs)
    {
        ArgumentNullException.ThrowIfNull(needs);
        return needs.All(e => e == Equipment.None);
    }

    /// <summary>
    /// True when the exercise lifts a weight, so a target weight makes sense:
    /// it needs something besides a bench, rack or pull-up bar. A pull-up needs a
    /// bar but lifts only your body.
    /// </summary>
    public static bool UsesWeight(IEnumerable<Equipment> needs)
    {
        ArgumentNullException.ThrowIfNull(needs);
        return needs.Any(e => !NoAddedWeight.Contains(e));
    }

    /// <summary>True when the user has every item the exercise needs.</summary>
    public static bool HasAll(IEnumerable<Equipment> needs, IReadOnlySet<Equipment> userHas)
    {
        ArgumentNullException.ThrowIfNull(needs);
        ArgumentNullException.ThrowIfNull(userHas);
        return needs.All(e => e == Equipment.None || userHas.Contains(e));
    }

    /// <summary>
    /// For people: "Dumbbell + Bench", "Barbell + Squat rack", or "Bodyweight"
    /// when nothing is needed. Items are in the order the equipment list has them.
    /// </summary>
    public static string Label(IEnumerable<Equipment> needs)
    {
        ArgumentNullException.ThrowIfNull(needs);
        var items = needs.Where(e => e != Equipment.None).Distinct().Order().ToList();
        return items.Count == 0 ? Label(Equipment.None) : string.Join(" + ", items.Select(Label));
    }

    /// <summary>One item for people, capitalized: "Dumbbell", "Pull-up bar", "Bodyweight" for None.</summary>
    public static string Label(Equipment equipment)
    {
        var text = DisplayNames.Equipment(equipment);
        return char.ToUpperInvariant(text[0]) + text[1..];
    }
}
