using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Services.Planning;

/// <summary>What the user picked when asking for a plan.</summary>
/// <param name="Focus">The goal the plan is built around.</param>
/// <param name="TrainingDays">The weekdays the user trains; 2 to 6 different days.</param>
/// <param name="Equipment">The equipment the user has. Bodyweight (<see cref="Equipment.None"/>) is always included.</param>
/// <param name="Seed">
/// Optional variety: a different seed starts each muscle's exercise list at a
/// different place. The same seed and inputs always give the same plan.
/// </param>
public sealed record PlanRequest(
    PlanFocus Focus,
    IReadOnlyCollection<DayOfWeek> TrainingDays,
    IReadOnlyCollection<Equipment> Equipment,
    int Seed = 0);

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
/// <item>Only Approved, Strength-kind exercises whose equipment the user has (or bodyweight) are used.</item>
/// <item>The picked weekdays are sorted Monday first, and the number of them decides the split.</item>
/// <item>Each day walks its muscle slots in order, taking the next exercise for that muscle
/// (sorted by name, then id) that is not already in the day, until the day is full.</item>
/// <item>Days of the same type continue where the previous one stopped, so they vary when the library allows.</item>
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

        var allowedEquipment = new HashSet<Equipment>(request.Equipment) { Equipment.None };
        var usable = exercises
            .Where(e => e.Status == ExerciseStatus.Approved
                && e.Kind == ExerciseKind.Strength
                && allowedEquipment.Contains(e.Equipment))
            .OrderBy(e => e.Name, StringComparer.Ordinal)
            .ThenBy(e => e.Id)
            .ToList();

        var weekdays = request.TrainingDays.OrderBy(PlanRules.MondayFirstIndex).ToList();
        var split = PlanRules.SplitFor(weekdays.Count);
        var sets = PlanRules.SetsFor(request.Focus);
        var reps = PlanRules.RepRangeFor(request.Focus).Low;
        var perDay = PlanRules.ExercisesPerDayFor(request.Focus);

        // One cursor per (day type, slot), shared by every day of that type, so
        // the second "Push" day carries on from where the first one stopped.
        var cursors = new Dictionary<(SplitDayType, int), int>();
        var plan = new WorkoutPlan { Focus = request.Focus, DaysPerWeek = weekdays.Count };

        for (var i = 0; i < weekdays.Count; i++)
        {
            var dayType = split[i];
            var picked = PickExercises(dayType, usable, perDay, request.Seed, cursors);
            if (picked.Count == 0)
            {
                errors.Add(
                    $"No exercises match the {PlanRules.DisplayName(dayType)} day on {weekdays[i]} "
                    + "with the equipment picked. Add more equipment.");
                continue;
            }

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
                        Sets = sets,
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

        return errors;
    }

    private static List<Exercise> PickExercises(
        SplitDayType dayType,
        List<Exercise> usable,
        int perDay,
        int seed,
        Dictionary<(SplitDayType, int), int> cursors)
    {
        var slots = PlanRules.MuscleSlotsFor(dayType);
        var candidatesBySlot = slots
            .Select(muscles => usable.Where(e => muscles.Contains(e.MuscleGroup)).ToList())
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
                var candidates = candidatesBySlot[slot];
                if (candidates.Count == 0)
                {
                    continue;
                }

                var key = (dayType, slot);
                if (!cursors.TryGetValue(key, out var cursor))
                {
                    cursor = PositiveModulo(seed, candidates.Count);
                }

                for (var tried = 0; tried < candidates.Count; tried++)
                {
                    var candidate = candidates[(cursor + tried) % candidates.Count];
                    if (usedToday.Add(candidate.Id))
                    {
                        picked.Add(candidate);
                        cursors[key] = (cursor + tried + 1) % candidates.Count;
                        addedThisRound = true;
                        break;
                    }
                }
            }
        }

        return picked;
    }

    private static int PositiveModulo(int value, int divisor) => ((value % divisor) + divisor) % divisor;
}
