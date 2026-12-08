using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Services.Planning;

/// <summary>What the user picked when asking for a plan.</summary>
/// <param name="Focus">The goal the plan is built around.</param>
/// <param name="TrainingDays">The weekdays the user trains; 2 to 6 different days.</param>
/// <param name="Equipment">
/// The equipment the user has. An exercise is only used when the user has every
/// item it needs. Exercises that need equipment are preferred; bodyweight ones
/// (no items) are always allowed as a fallback.
/// </param>
/// <param name="Seed">
/// Optional variety: a different seed starts each muscle's exercise list at a
/// different place. The same seed and inputs always give the same plan.
/// </param>
/// <param name="Minutes">
/// How long each workout can be, one of <see cref="WorkoutLengths.Minutes"/>;
/// null for the focus's standard day.
/// </param>
public sealed record PlanRequest(
    PlanFocus Focus,
    IReadOnlyCollection<DayOfWeek> TrainingDays,
    IReadOnlyCollection<Equipment> Equipment,
    int Seed = 0,
    int? Minutes = null);

/// <summary>Either a generated plan or the reasons one could not be made.</summary>
public sealed class PlanGenerationResult
{
    private PlanGenerationResult(WorkoutPlan? plan, IReadOnlyList<string> errors)
    {
        Plan = plan;
        Errors = errors;
    }

    /// <summary>The unsaved plan; null when <see cref="Errors"/> is not empty.</summary>
    public WorkoutPlan? Plan { get; }

    public IReadOnlyList<string> Errors { get; }

    public bool Succeeded => Plan is not null;

    public static PlanGenerationResult Success(WorkoutPlan plan) => new(plan, []);

    public static PlanGenerationResult Failure(IReadOnlyList<string> errors) => new(null, errors);
}

/// <summary>
/// Builds a weekly plan from the exercise library using fixed rules (see
/// <see cref="PlanRules"/>). Pure logic: no database, no network, no AI, no
/// hidden randomness. The plan it returns is not saved and has no ids.
/// </summary>
/// <remarks>
/// How a plan is built:
/// <list type="number">
/// <item>Only Approved, Strength-kind exercises are used, and only when the user has every
/// item of equipment they need (Barbell + Squat rack needs both). Bodyweight exercises need none.</item>
/// <item>Equipment the user picked comes first: each slot takes an exercise that needs some of
/// their equipment when one is left for it, and a bodyweight one only when none is.</item>
/// <item>The picked weekdays are sorted Monday first, and the number of them decides the split.</item>
/// <item>Each day walks its muscle slots in order, taking the next exercise for that muscle
/// (sorted by name, then id) that is not already in the day, until the day is full.
/// Equipment and bodyweight exercises each keep their own place in that order.</item>
/// <item>Days of the same type continue where the previous one stopped, so they vary when the library allows.</item>
/// <item>With a workout length, the exercises and sets are chosen to fit it (see
/// <see cref="PlanRules.ExercisesPerDayFor(PlanFocus, int)"/>). A short day also takes
/// compound lifts first.</item>
/// <item>A day that cannot be filled gets fewer exercises. A day with none at all is an error.</item>
/// </list>
/// </remarks>
public sealed class PlanGenerator
{
    public PlanGenerationResult Generate(PlanRequest request, IEnumerable<Exercise> exercises)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(exercises);

        var errors = Validate(request);
        if (errors.Count > 0)
        {
            return PlanGenerationResult.Failure(errors);
        }

        var userHas = new HashSet<Equipment>(request.Equipment);
        var usable = exercises
            .Where(e => e.Status == ExerciseStatus.Approved
                && e.Kind == ExerciseKind.Strength
                && EquipmentNeeds.HasAll(e.Equipment.Select(x => x.Equipment), userHas))
            .OrderBy(e => e.Name, StringComparer.Ordinal)
            .ThenBy(e => e.Id)
            .ToList();
        var tiers = PlanRules.PreferenceTiers(usable);
        var minutes = request.Minutes;
        if (minutes is { } length && PlanRules.IsShort(request.Focus, length))
        {
            // Within the user's equipment, then within bodyweight: compound lifts first.
            tiers =
            [
                .. tiers.SelectMany(tier => new IReadOnlyList<Exercise>[]
                {
                    [.. tier.Where(PlanRules.IsCompound)],
                    [.. tier.Where(e => !PlanRules.IsCompound(e))],
                }),
            ];
        }

        var weekdays = request.TrainingDays.OrderBy(PlanRules.MondayFirstIndex).ToList();
        var split = PlanRules.SplitFor(weekdays.Count);
        var sets = PlanRules.SetsFor(request.Focus);
        var reps = PlanRules.RepRangeFor(request.Focus).Low;
        var perDay = minutes is { } m
            ? PlanRules.ExercisesPerDayFor(request.Focus, m)
            : PlanRules.ExercisesPerDayFor(request.Focus);

        // One cursor per (day type, slot, tier), shared by every day of that
        // type, so the second "Push" day carries on from where the first one stopped.
        var cursors = new Dictionary<(SplitDayType, int, int), int>();
        var plan = new WorkoutPlan { Focus = request.Focus, DaysPerWeek = weekdays.Count, MinutesPerWorkout = minutes };

        for (var i = 0; i < weekdays.Count; i++)
        {
            var dayType = split[i];
            var picked = PickExercises(dayType, tiers, perDay, request.Seed, cursors);
            if (picked.Count == 0)
            {
                errors.Add(
                    $"No exercises match the {PlanRules.DisplayName(dayType)} day on {weekdays[i]} "
                    + "with the equipment picked. Add more equipment.");
                continue;
            }

            var daySets = minutes is { } fit
                ? PlanRules.SetsForDay(request.Focus, fit, picked)
                : [.. picked.Select(_ => sets)];

            plan.Days.Add(new PlanDay
            {
                DayOfWeek = weekdays[i],
                Name = PlanRules.DisplayName(dayType),
                Exercises =
                [
                    .. picked.Select((exercise, index) => new PlannedExercise
                    {
                        ExerciseId = exercise.Id,
                        Order = index + 1,
                        Sets = daySets[index],
                        Reps = reps,
                        WeightLb = null,
                    }),
                ],
            });
        }

        return errors.Count > 0 ? PlanGenerationResult.Failure(errors) : PlanGenerationResult.Success(plan);
    }

    private static List<string> Validate(PlanRequest request)
    {
        var errors = new List<string>();

        if (!Enum.IsDefined(request.Focus))
        {
            errors.Add("Pick a focus: Strength, Muscle, Endurance or General.");
        }

        if (request.TrainingDays is null)
        {
            errors.Add($"Pick between {PlanRules.MinTrainingDays} and {PlanRules.MaxTrainingDays} training days.");
        }
        else
        {
            if (request.TrainingDays.Any(d => !Enum.IsDefined(d)))
            {
                errors.Add("One of the training days is not a day of the week.");
            }

            if (request.TrainingDays.Distinct().Count() != request.TrainingDays.Count)
            {
                errors.Add("Each training day can only be picked once.");
            }

            var distinctDays = request.TrainingDays.Distinct().Count();
            if (distinctDays is < PlanRules.MinTrainingDays or > PlanRules.MaxTrainingDays)
            {
                errors.Add($"Pick between {PlanRules.MinTrainingDays} and {PlanRules.MaxTrainingDays} training days.");
            }
        }

        if (request.Equipment is null)
        {
            errors.Add("Pick the equipment you have, or none for bodyweight only.");
        }
        else if (request.Equipment.Any(e => !Enum.IsDefined(e)))
        {
            errors.Add("One of the equipment choices is not recognized.");
        }

        if (request.Minutes is { } minutes && !WorkoutLengths.Minutes.Contains(minutes))
        {
            errors.Add($"Pick how long each workout can be: {string.Join(", ", WorkoutLengths.Minutes)} minutes.");
        }

        return errors;
    }

    private static List<Exercise> PickExercises(
        SplitDayType dayType,
        IReadOnlyList<IReadOnlyList<Exercise>> tiers,
        int perDay,
        int seed,
        Dictionary<(SplitDayType, int, int), int> cursors)
    {
        var slots = PlanRules.MuscleSlotsFor(dayType);

        // For each slot, its candidates in each tier: the user's equipment first, then bodyweight.
        var candidatesBySlot = slots
            .Select(muscles => tiers
                .Select(tier => tier.Where(e => muscles.Contains(e.MuscleGroup)).ToList())
                .ToList())
            .ToList();

        var picked = new List<Exercise>();
        var usedToday = new HashSet<Guid>();

        // Walk the slots round and round until the day is full or a whole
        // round adds nothing (the library has run out of matching exercises).
        var addedThisRound = true;
        while (picked.Count < perDay && addedThisRound)
        {
            addedThisRound = false;
            for (var slot = 0; slot < slots.Count && picked.Count < perDay; slot++)
            {
                for (var tier = 0; tier < tiers.Count; tier++)
                {
                    var candidate = TakeNext(candidatesBySlot[slot][tier], (dayType, slot, tier), seed, usedToday, cursors);
                    if (candidate is not null)
                    {
                        picked.Add(candidate);
                        addedThisRound = true;
                        break;
                    }
                }
            }
        }

        return picked;
    }

    /// <summary>
    /// Takes the next candidate, from this cursor's place, that is not already in
    /// the day, and moves the cursor past it. Null when every candidate is used.
    /// </summary>
    private static Exercise? TakeNext(
        List<Exercise> candidates,
        (SplitDayType, int, int) key,
        int seed,
        HashSet<Guid> usedToday,
        Dictionary<(SplitDayType, int, int), int> cursors)
    {
        if (candidates.Count == 0)
        {
            return null;
        }

        if (!cursors.TryGetValue(key, out var cursor))
        {
            cursor = PositiveModulo(seed, candidates.Count);
        }

        for (var tried = 0; tried < candidates.Count; tried++)
        {
            var candidate = candidates[(cursor + tried) % candidates.Count];
            if (usedToday.Add(candidate.Id))
            {
                cursors[key] = (cursor + tried + 1) % candidates.Count;
                return candidate;
            }
        }

        return null;
    }

    private static int PositiveModulo(int value, int divisor) => ((value % divisor) + divisor) % divisor;
}
