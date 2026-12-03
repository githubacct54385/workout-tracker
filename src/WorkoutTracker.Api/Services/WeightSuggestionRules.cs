using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;
using WorkoutTracker.Shared.Units;

namespace WorkoutTracker.Api.Services;

/// <summary>A small and a bigger step, in the user's unit (lb or kg), or in reps per set for bodyweight.</summary>
public readonly record struct StepSizes(decimal Small, decimal Bigger);

/// <summary>
/// The fixed rules for suggesting a weight increase (#27). Everything is
/// worked out from the user's logged sets; nothing extra is stored.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>A session "hit every rep" when it has at least the planned number of
/// sets and every set reached the top of the rep range.</item>
/// <item>A suggestion is made only when the last session hit every rep.</item>
/// <item>A "Stay" is a session that followed one that hit every rep, without
/// going up: the same or a lower weight (or, for bodyweight, the same or fewer
/// reps per set). After <see cref="StaysBeforeQuietLine"/> in a row the card
/// becomes a quieter line.</item>
/// </list>
/// </remarks>
public static class WeightSuggestionRules
{
    /// <summary>"Stay" answers in a row after which the card becomes a quieter line.</summary>
    public const int StaysBeforeQuietLine = 3;

    /// <summary>How many past sessions of an exercise the rules look at: the last one, plus enough to count the Stays.</summary>
    public const int SessionsNeeded = StaysBeforeQuietLine + 1;

    private static readonly HashSet<MuscleGroup> LowerBody =
    [
        MuscleGroup.Quads,
        MuscleGroup.Hamstrings,
        MuscleGroup.Glutes,
        MuscleGroup.Adductors,
        MuscleGroup.Calves,
        MuscleGroup.LowerBack,
    ];

    /// <summary>
    /// True when a session's sets reached the target: at least
    /// <paramref name="plannedSets"/> sets, each with at least
    /// <paramref name="targetReps"/> reps (the top of the rep range).
    /// </summary>
    public static bool HitEveryRep(IReadOnlyCollection<SetLog> sets, int plannedSets, int targetReps)
    {
        ArgumentNullException.ThrowIfNull(sets);
        return sets.Count > 0 && sets.Count >= plannedSets && sets.All(s => s.Reps >= targetReps);
    }

    /// <summary>
    /// The weight a session was done at: the weight of its last set with one,
    /// the same weight the set logger offers. Null when no set has a weight.
    /// </summary>
    public static decimal? WorkingWeightLb(IReadOnlyCollection<SetLog> sets)
    {
        ArgumentNullException.ThrowIfNull(sets);
        return sets.OrderBy(s => s.SetNumber).LastOrDefault(s => s.WeightLb is not null)?.WeightLb;
    }

    /// <summary>The reps per set a bodyweight session was done at: its lowest set.</summary>
    public static int RepsPerSet(IReadOnlyCollection<SetLog> sets)
    {
        ArgumentNullException.ThrowIfNull(sets);
        return sets.Count == 0 ? 0 : sets.Min(s => s.Reps);
    }

    /// <summary>
    /// How many "Stay" answers in a row end with the most recent session.
    /// <paramref name="newestFirst"/> holds the past sessions of one exercise,
    /// most recent first. Each session counts as a Stay when the session
    /// before it hit every rep and this one did not go up.
    /// </summary>
    public static int StaysInARow(
        IReadOnlyList<IReadOnlyCollection<SetLog>> newestFirst, int plannedSets, int targetReps, bool isBodyweight)
    {
        ArgumentNullException.ThrowIfNull(newestFirst);
        var stays = 0;
        for (var i = 0; i + 1 < newestFirst.Count; i++)
        {
            var later = newestFirst[i];
            var earlier = newestFirst[i + 1];
            if (!HitEveryRep(earlier, plannedSets, targetReps) || WentUp(earlier, later, isBodyweight))
            {
                break;
            }

            stays++;
        }

        return stays;
    }

    /// <summary>
    /// The step sizes for an exercise, in the user's unit. The step comes from
    /// the item that adds weight: a barbell first, then dumbbells or
    /// kettlebells, then machines, cables or bands. Benches, racks and pull-up
    /// bars don't count. A barbell exercise whose main muscle is in the legs,
    /// hips or lower back takes the lower-body steps.
    /// </summary>
    /// <remarks>
    /// <code>
    /// Equipment                  lb         kg
    /// Dumbbells / kettlebells    2.5 / 5    1 / 2.5
    /// Barbell, upper body        5 / 10     2.5 / 5
    /// Barbell, lower body        10 / 20    5 / 10
    /// Machines / cables / bands  5 / 10     2.5 / 5
    /// </code>
    /// </remarks>
    public static StepSizes WeightSteps(IEnumerable<Equipment> equipment, MuscleGroup mainMuscle, WeightUnit unit)
    {
        ArgumentNullException.ThrowIfNull(equipment);
        var items = equipment.ToHashSet();
        var kg = unit == WeightUnit.Kg;
        if (items.Contains(Equipment.Barbell))
        {
            return LowerBody.Contains(mainMuscle)
                ? kg ? new(5m, 10m) : new(10m, 20m)
                : kg ? new(2.5m, 5m) : new(5m, 10m);
        }

        if (items.Contains(Equipment.Dumbbell) || items.Contains(Equipment.Kettlebell))
        {
            return kg ? new(1m, 2.5m) : new(2.5m, 5m);
        }

        return kg ? new(2.5m, 5m) : new(5m, 10m);
    }

    /// <summary>The bodyweight steps: one or two more reps per set.</summary>
    public static StepSizes RepSteps => new(1m, 2m);

    /// <summary>
    /// A weight one step up from <paramref name="lastWeightLb"/>, in pounds. The
    /// step is added to the weight as the user sees it, and the result is
    /// rounded to the nearest half unit, so the button shows a round number
    /// in the user's unit (12.5 kg, not 12.4 kg). Null when it would pass the
    /// heaviest weight a set can have.
    /// </summary>
    public static decimal? StepUpLb(decimal lastWeightLb, decimal step, WeightUnit unit)
    {
        var shown = UnitConversion.ToDisplayWeight(lastWeightLb, unit) + step;
        var rounded = Math.Round(shown * 2m, MidpointRounding.AwayFromZero) / 2m;
        var pounds = UnitConversion.ToStoredPounds(rounded, unit);
        return pounds > SetLimits.MaxWeightLb ? null : pounds;
    }

    /// <summary>
    /// The suggestion for one exercise, or null when there is none: nothing
    /// was logged before, or the last session missed reps.
    /// </summary>
    /// <param name="newestFirst">The past sessions of the exercise, most recent first (today not included).</param>
    /// <param name="plannedSets">Today's planned sets.</param>
    /// <param name="targetReps">Today's top of the rep range.</param>
    /// <param name="equipment">What the exercise needs.</param>
    /// <param name="mainMuscle">Its main muscle group.</param>
    /// <param name="unit">The user's weight unit.</param>
    public static WeightSuggestionDto? Suggest(
        IReadOnlyList<IReadOnlyCollection<SetLog>> newestFirst,
        int plannedSets,
        int targetReps,
        IReadOnlyCollection<Equipment> equipment,
        MuscleGroup mainMuscle,
        WeightUnit unit)
    {
        ArgumentNullException.ThrowIfNull(newestFirst);
        ArgumentNullException.ThrowIfNull(equipment);
        if (newestFirst.Count == 0 || !HitEveryRep(newestFirst[0], plannedSets, targetReps))
        {
            return null;
        }

        var last = newestFirst[0];
        var isBodyweight = !EquipmentNeeds.UsesWeight(equipment);
        var stays = StaysInARow(newestFirst, plannedSets, targetReps, isBodyweight);
        var quiet = stays >= StaysBeforeQuietLine;
        var lastReps = RepsPerSet(last);

        if (isBodyweight)
        {
            var steps = RepSteps;
            return new WeightSuggestionDto(
                null,
                lastReps,
                null,
                null,
                Math.Min(lastReps + (int)steps.Small, SetLimits.MaxReps),
                Math.Min(lastReps + (int)steps.Bigger, SetLimits.MaxReps),
                stays,
                quiet);
        }

        if (WorkingWeightLb(last) is not { } lastWeight)
        {
            return null;
        }

        var weightSteps = WeightSteps(equipment, mainMuscle, unit);
        return new WeightSuggestionDto(
            lastWeight,
            lastReps,
            StepUpLb(lastWeight, weightSteps.Small, unit),
            StepUpLb(lastWeight, weightSteps.Bigger, unit),
            null,
            null,
            stays,
            quiet);
    }

    private static bool WentUp(IReadOnlyCollection<SetLog> earlier, IReadOnlyCollection<SetLog> later, bool isBodyweight) =>
        isBodyweight
            ? RepsPerSet(later) > RepsPerSet(earlier)
            : (WorkingWeightLb(later) ?? 0m) > (WorkingWeightLb(earlier) ?? 0m);
}
