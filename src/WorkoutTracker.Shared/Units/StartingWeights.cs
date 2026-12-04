using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Shared.Units;

/// <summary>
/// The quick-pick buttons offered for an exercise done for the first time,
/// with no weight yet: common weights in the user's unit, by equipment.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Barbell (anything that needs one): 45/65/95/135 lb or 20/30/40/60 kg.</item>
/// <item>Dumbbell: 10/15/20/25 lb or 5/7.5/10/12.5 kg.</item>
/// <item>Anything else that lifts a weight: 10/20/30/40 lb or 5/10/15/20 kg.</item>
/// <item>Exercises that lift no weight get none.</item>
/// </list>
/// </remarks>
public static class StartingWeights
{
    private static readonly decimal[] BarbellLb = [45m, 65m, 95m, 135m];
    private static readonly decimal[] BarbellKg = [20m, 30m, 40m, 60m];
    private static readonly decimal[] DumbbellLb = [10m, 15m, 20m, 25m];
    private static readonly decimal[] DumbbellKg = [5m, 7.5m, 10m, 12.5m];
    private static readonly decimal[] OtherLb = [10m, 20m, 30m, 40m];
    private static readonly decimal[] OtherKg = [5m, 10m, 15m, 20m];

    /// <summary>The weights to offer, in the user's unit, lightest first; empty when the exercise lifts no weight.</summary>
    public static IReadOnlyList<decimal> QuickPicks(IReadOnlyCollection<Equipment> equipment, WeightUnit unit)
    {
        ArgumentNullException.ThrowIfNull(equipment);
        if (!EquipmentNeeds.UsesWeight(equipment))
        {
            return [];
        }

        var kg = unit == WeightUnit.Kg;
        return equipment.Contains(Equipment.Barbell) ? (kg ? BarbellKg : BarbellLb)
            : equipment.Contains(Equipment.Dumbbell) ? (kg ? DumbbellKg : DumbbellLb)
            : kg ? OtherKg : OtherLb;
    }
}
