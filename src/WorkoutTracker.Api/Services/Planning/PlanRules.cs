using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Services.Planning;

/// <summary>The kind of workout a plan day is, which decides the muscles it trains.</summary>
public enum SplitDayType
{
    FullBody,
    Upper,
    Lower,
    Push,
    Pull,
    Legs,
}

/// <summary>The target reps for one set, from <see cref="Low"/> to <see cref="High"/>.</summary>
public readonly record struct RepRange(int Low, int High)
{
    /// <summary>"5" when the range is a single number, otherwise "8–12".</summary>
    public override string ToString() =>
        Low == High
            ? Low.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{Low}–{High}");
}

/// <summary>
/// The fixed rules the plan generator follows. Every rule lives here so it can
/// be read and changed in one place.
/// </summary>
public static class PlanRules
{
    public const int MinTrainingDays = 2;

    public const int MaxTrainingDays = 6;

    /// <summary>The muscles a single "back" slot on full-body and upper-body days can use.</summary>
    private static readonly MuscleGroup[] BackMuscles = [MuscleGroup.Lats, MuscleGroup.UpperBack];

    /// <summary>Lower-body slot used only when a leg day needs a sixth exercise (Endurance).</summary>
    private static readonly MuscleGroup[] LowerBackOrAdductors = [MuscleGroup.LowerBack, MuscleGroup.Adductors];

    /// <summary>
    /// The muscles each day type trains, in the order exercises are picked.
    /// Each slot is one exercise and lists the muscles it may use. When a day
    /// needs more exercises than it has slots, the slots are used again from the top.
    /// </summary>
    private static readonly Dictionary<SplitDayType, MuscleGroup[][]> MusclesByDayType = new()
    {
        [SplitDayType.FullBody] =
        [
            [MuscleGroup.Quads],
            [MuscleGroup.Chest],
            BackMuscles,
            [MuscleGroup.Hamstrings, MuscleGroup.Glutes],
            [MuscleGroup.Shoulders],
            [MuscleGroup.Core, MuscleGroup.FullBody],
        ],
        [SplitDayType.Upper] =
        [
            [MuscleGroup.Chest],
            BackMuscles,
            [MuscleGroup.Shoulders],
            [MuscleGroup.Biceps],
            [MuscleGroup.Triceps],
        ],
        [SplitDayType.Lower] =
        [
            [MuscleGroup.Quads],
            [MuscleGroup.Hamstrings],
            [MuscleGroup.Glutes],
            [MuscleGroup.Calves],
            [MuscleGroup.Core],
            LowerBackOrAdductors,
        ],
        [SplitDayType.Push] =
        [
            [MuscleGroup.Chest],
            [MuscleGroup.Shoulders],
            [MuscleGroup.Triceps],
        ],
        [SplitDayType.Pull] =
        [
            [MuscleGroup.Lats],
            [MuscleGroup.UpperBack],
            [MuscleGroup.Biceps],
            [MuscleGroup.Forearms],
        ],
        [SplitDayType.Legs] =
        [
            [MuscleGroup.Quads],
            [MuscleGroup.Hamstrings],
            [MuscleGroup.Glutes],
            [MuscleGroup.Calves],
            [MuscleGroup.Core],
            LowerBackOrAdductors,
        ],
    };

    /// <summary>Sets per exercise: Strength 5, Muscle 4, Endurance 3, General 3.</summary>
    public static int SetsFor(PlanFocus focus) => focus switch
    {
        PlanFocus.Strength => 5,
        PlanFocus.Muscle => 4,
        PlanFocus.Endurance => 3,
        PlanFocus.General => 3,
        _ => throw new ArgumentOutOfRangeException(nameof(focus), focus, "Unknown plan focus."),
    };

    /// <summary>
    /// Reps per set: Strength 5, Muscle 8–12, Endurance 15–20, General 10.
    /// A planned exercise stores <see cref="RepRange.Low"/>; the range is shown from the plan's focus.
    /// </summary>
    public static RepRange RepRangeFor(PlanFocus focus) => focus switch
    {
        PlanFocus.Strength => new RepRange(5, 5),
        PlanFocus.Muscle => new RepRange(8, 12),
        PlanFocus.Endurance => new RepRange(15, 20),
        PlanFocus.General => new RepRange(10, 10),
        _ => throw new ArgumentOutOfRangeException(nameof(focus), focus, "Unknown plan focus."),
    };

    /// <summary>Exercises per training day: Strength 4, Muscle 5, General 5, Endurance 6.</summary>
    public static int ExercisesPerDayFor(PlanFocus focus) => focus switch
    {
        PlanFocus.Strength => 4,
        PlanFocus.Muscle => 5,
        PlanFocus.General => 5,
        PlanFocus.Endurance => 6,
        _ => throw new ArgumentOutOfRangeException(nameof(focus), focus, "Unknown plan focus."),
    };

    /// <summary>The fewest sets an exercise gets when time is short.</summary>
    public const int MinSetsPerExercise = 2;

    /// <summary>The most exercises a day gets, however long it can be.</summary>
    public const int MaxExercisesPerDay = 10;

    /// <summary>The most sets one exercise gets: Strength 6, otherwise 5.</summary>
    public static int MaxSetsFor(PlanFocus focus) => focus == PlanFocus.Strength ? 6 : 5;

    /// <summary>
    /// How many sets fit in a workout of this many minutes, by the same
    /// estimate the app shows (<see cref="WorkoutDuration"/>).
    /// </summary>
    public static int SetsThatFit(PlanFocus focus, int minutes) =>
        minutes * 60 / (WorkoutDuration.RestSecondsFor(focus) + WorkoutDuration.WorkSecondsPerSet);

    /// <summary>True when the focus's standard day does not fit in this many minutes.</summary>
    public static bool IsShort(PlanFocus focus, int minutes) =>
        SetsThatFit(focus, minutes) < ExercisesPerDayFor(focus) * SetsFor(focus);

    /// <summary>
    /// How many exercises a day of this length has. A short day keeps the
    /// standard number, with fewer sets each, and drops exercises only when
    /// they would fall under <see cref="MinSetsPerExercise"/>. A long day gets
    /// one more set per exercise first, then more exercises.
    /// </summary>
    public static int ExercisesPerDayFor(PlanFocus focus, int minutes)
    {
        var fit = SetsThatFit(focus, minutes);
        var standard = ExercisesPerDayFor(focus);
        return IsShort(focus, minutes)
            ? Math.Clamp(fit / MinSetsPerExercise, 1, standard)
            : Math.Clamp(fit / (SetsFor(focus) + 1), standard, MaxExercisesPerDay);
    }

    /// <summary>
    /// The sets for each of a day's exercises, shared as evenly as possible.
    /// Compound lifts get the spare sets first, so smaller accessory work is
    /// the first to lose a set. Returned in the order of <paramref name="exercises"/>.
    /// </summary>
    public static IReadOnlyList<int> SetsForDay(PlanFocus focus, int minutes, IReadOnlyList<Exercise> exercises)
    {
        ArgumentNullException.ThrowIfNull(exercises);

        var count = exercises.Count;
        var maxEach = IsShort(focus, minutes) ? SetsFor(focus) : MaxSetsFor(focus);
        var total = Math.Min(SetsThatFit(focus, minutes), count * maxEach);

        var sets = Enumerable.Repeat(total / count, count).ToArray();
        foreach (var index in Enumerable.Range(0, count).OrderBy(i => IsCompound(exercises[i]) ? 0 : 1).Take(total % count))
        {
            sets[index]++;
        }

        return sets;
    }

    /// <summary>
    /// A big lift that works several muscles: squats, deadlifts, presses, rows
    /// and the like. It has at least two helper muscles and mainly works a
    /// large muscle, so arm, calf and core work never counts.
    /// </summary>
    public static bool IsCompound(Exercise exercise)
    {
        ArgumentNullException.ThrowIfNull(exercise);

        return exercise.HelperMuscles.Count >= 2
            && exercise.MuscleGroup is not (MuscleGroup.Biceps or MuscleGroup.Triceps or MuscleGroup.Forearms
                or MuscleGroup.Calves or MuscleGroup.Core);
    }

    /// <summary>
    /// The day types for a week with this many training days:
    /// 2–3 days full body, 4 days upper/lower alternating, 5–6 days push/pull/legs repeating.
    /// </summary>
    public static IReadOnlyList<SplitDayType> SplitFor(int trainingDays)
    {
        if (trainingDays is < MinTrainingDays or > MaxTrainingDays)
        {
            throw new ArgumentOutOfRangeException(
                nameof(trainingDays),
                trainingDays,
                $"Pick between {MinTrainingDays} and {MaxTrainingDays} training days.");
        }

        SplitDayType[] cycle = trainingDays switch
        {
            <= 3 => [SplitDayType.FullBody],
            4 => [SplitDayType.Upper, SplitDayType.Lower],
            _ => [SplitDayType.Push, SplitDayType.Pull, SplitDayType.Legs],
        };

        return [.. Enumerable.Range(0, trainingDays).Select(i => cycle[i % cycle.Length])];
    }

    /// <summary>The name shown for a plan day of this type.</summary>
    public static string DisplayName(SplitDayType dayType) => dayType switch
    {
        SplitDayType.FullBody => "Full body",
        SplitDayType.Upper => "Upper body",
        SplitDayType.Lower => "Lower body",
        SplitDayType.Push => "Push",
        SplitDayType.Pull => "Pull",
        SplitDayType.Legs => "Legs",
        _ => throw new ArgumentOutOfRangeException(nameof(dayType), dayType, "Unknown day type."),
    };

    /// <summary>
    /// Splits the usable exercises into the order they are preferred in: first
    /// the ones that need equipment (the user has all of it by now), then
    /// bodyweight ones, which need none. A slot only takes a bodyweight exercise
    /// when no unused equipment exercise is left for it. Each tier keeps the
    /// order it is given.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<Exercise>> PreferenceTiers(IEnumerable<Exercise> usable)
    {
        ArgumentNullException.ThrowIfNull(usable);

        var list = usable as IReadOnlyCollection<Exercise> ?? [.. usable];
        return
        [
            [.. list.Where(e => !IsBodyweight(e))],
            [.. list.Where(IsBodyweight)],
        ];
    }

    private static bool IsBodyweight(Exercise exercise) =>
        EquipmentNeeds.IsBodyweight(exercise.Equipment.Select(e => e.Equipment));

    /// <summary>The muscle slots for a day type, in pick order. Each slot is one exercise.</summary>
    public static IReadOnlyList<IReadOnlyList<MuscleGroup>> MuscleSlotsFor(SplitDayType dayType) =>
        MusclesByDayType[dayType];

    /// <summary>Position of a weekday in a Monday-first week (Monday 0, Sunday 6).</summary>
    public static int MondayFirstIndex(DayOfWeek day) => ((int)day + 6) % 7;
}
