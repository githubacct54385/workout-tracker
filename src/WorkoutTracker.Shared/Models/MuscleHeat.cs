namespace WorkoutTracker.Shared.Models;

/// <summary>How hard a muscle is worked, compared with the most-worked one (#37).</summary>
public enum HeatLevel
{
    /// <summary>Under a third of the top score.</summary>
    Light,

    /// <summary>From a third to under two thirds of the top score.</summary>
    Moderate,

    /// <summary>Two thirds of the top score or more.</summary>
    Main,
}

/// <summary>One exercise's part in a muscle map.</summary>
/// <param name="Name">The exercise's name.</param>
/// <param name="Main">Its main muscle.</param>
/// <param name="Helpers">Muscles that help.</param>
/// <param name="Sets">Sets planned, or logged.</param>
public sealed record MuscleWork(string Name, MuscleGroup Main, IReadOnlyList<MuscleGroup> Helpers, int Sets);

/// <summary>
/// The muscle map's scoring: each set counts 1 for the main muscle and 0.5 for
/// each helper, and each muscle is shaded against the top score. A full body
/// exercise shades every muscle not otherwise worked lightly.
/// </summary>
public static class MuscleHeat
{
    /// <summary>The level of every muscle worked; muscles not in the result were not worked.</summary>
    public static IReadOnlyDictionary<MuscleGroup, HeatLevel> Levels(IEnumerable<MuscleWork> work)
    {
        // Counted in half sets, so the arithmetic stays whole.
        var scores = new Dictionary<MuscleGroup, int>();
        var fullBody = false;
        foreach (var item in work.Where(w => w.Sets > 0))
        {
            foreach (var muscle in item.Helpers.Prepend(item.Main).Distinct())
            {
                if (muscle == MuscleGroup.FullBody)
                {
                    fullBody = true;
                    continue;
                }

                scores[muscle] = scores.GetValueOrDefault(muscle) + (item.Sets * (muscle == item.Main ? 2 : 1));
            }
        }

        var top = scores.Count == 0 ? 0 : scores.Values.Max();
        var levels = scores.ToDictionary(
            s => s.Key,
            s => s.Value * 3 >= top * 2 ? HeatLevel.Main : s.Value * 3 >= top ? HeatLevel.Moderate : HeatLevel.Light);
        if (fullBody)
        {
            foreach (var muscle in Enum.GetValues<MuscleGroup>().Where(m => m != MuscleGroup.FullBody))
            {
                levels.TryAdd(muscle, HeatLevel.Light);
            }
        }

        return levels;
    }

    /// <summary>True when the exercise works the muscle, as its main one or as a helper.</summary>
    public static bool Works(MuscleWork work, MuscleGroup muscle) =>
        work.Main == muscle || work.Main == MuscleGroup.FullBody || work.Helpers.Contains(muscle);
}
