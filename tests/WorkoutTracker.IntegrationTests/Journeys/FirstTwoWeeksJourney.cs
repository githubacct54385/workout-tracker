using System.Globalization;
using System.Net;
using System.Text.Json;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;
using WorkoutTracker.Shared.Units;

namespace WorkoutTracker.IntegrationTests.Journeys;

/// <summary>
/// The 16 steps of "a user's first two weeks" from #31, for one user who starts
/// in <see cref="StartUnit"/>. Each step is a method; <see cref="RunThroughAsync"/>
/// replays the journey from step 1 up to a step, running only the steps whose
/// feature is on (see <see cref="JourneyFeatures"/>).
/// </summary>
/// <remarks>
/// A few steps also check things that need later features (for example step 9
/// checks the unit, the plan once #18 is on, and the logged sets once #20 is
/// on). Those checks are guarded with <see cref="JourneyFeatures.IsOn"/> inside
/// the step.
/// <para>
/// Exercises that lift no weight (bodyweight, or only a bench, rack or
/// pull-up bar) can be on the plan too. Their sets are logged with no
/// weight, as the API requires, and they never get a starting weight.
/// </para>
/// </remarks>
internal sealed class FirstTwoWeeksJourney
{
    private const int MuscleSets = 4;
    private const int MuscleMinReps = 8;
    private const int MuscleMaxReps = 12;
    private const int ExercisesPerMuscleDay = 5;
    private static readonly int[] MissedReps = [12, 10, 9, 8];

    private readonly TestAppFactory _factory;
    private readonly Action<DateTimeOffset>? _moveClock;

    // What the user did, so later steps can check it is still there.
    private readonly Dictionary<Guid, decimal> _weightLbByExercise = [];
    private readonly Dictionary<DateOnly, List<(Guid SetId, int Reps, decimal? WeightLb)>> _setsByDay = [];
    private Guid? _planId;
    private Guid? _missedRepsExercise;

    public FirstTwoWeeksJourney(TestAppFactory factory, WeightUnit startUnit, Action<DateTimeOffset>? moveClock)
    {
        _factory = factory;
        _moveClock = moveClock;
        StartUnit = startUnit;

        // The fake clock can't go back, and every test replays the journey from
        // step 1, so each journey starts on the first Monday after the clock's
        // current date and only moves forward from there.
        var today = factory.Today;
        Week1Monday = today.AddDays(7 - (((int)today.DayOfWeek + 6) % 7));
        User = new JourneyDriver(factory.CreateBrowserClient(), $"journey-{Guid.NewGuid():N}@example.test");
    }

    public WeightUnit StartUnit { get; }

    /// <summary>Monday of week 1: the first Monday after the app clock's date when the journey was made.</summary>
    public DateOnly Week1Monday { get; }

    public WeightUnit OtherUnit => StartUnit == WeightUnit.Lb ? WeightUnit.Kg : WeightUnit.Lb;

    public JourneyDriver User { get; }

    /// <summary>The starting weight: 20 lb for the lb run, 10 kg for the kg run, stored in pounds.</summary>
    public decimal StartingWeightLb =>
        StartUnit == WeightUnit.Lb ? 20m : UnitConversion.ToStoredPounds(10m, WeightUnit.Kg);

    private static object MuscleChoices => new
    {
        focus = PlanFocus.Muscle,
        trainingDays = new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday },
        equipment = new[] { Equipment.Dumbbell },
    };

    private static object StrengthChoices => new
    {
        focus = PlanFocus.Strength,
        trainingDays = new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday },
        equipment = new[] { Equipment.Dumbbell },
    };

    /// <summary>Each step, with the skip reason of the feature it needs (null: works today).</summary>
    private IReadOnlyList<(string? Needs, Func<Task> Run)> Steps =>
    [
        (null, Step01_SignUpAndSetWeightUnitAsync),
        (JourneyFeatures.Plans, Step02_CreatePlanStartingTodayAsync),
        (JourneyFeatures.Today, Step03_TodayIsAFullBodyDayAsync),
        (JourneyFeatures.SetLogging, Step04_LogEverySetWithOneClickAsync),
        (JourneyFeatures.SetLogging, Step05_DayShowsTwentyOfTwentySetsAsync),
        (JourneyFeatures.Today, Step06_TuesdayIsARestDayAsync),
        (JourneyFeatures.SetLogging, Step07_WednesdayAndFridayWithMissedRepsAsync),
        (null, Step08_LogOutAsync),
        (null, Step09_LogBackInAndEverythingIsStillThereAsync),
        (JourneyFeatures.WeightSuggestions, Step10_WeightSuggestionsAsync),
        (JourneyFeatures.WeightSuggestions, Step11_LogMondayAtTheNewWeightsAsync),
        (null, Step12_SwitchUnitsAndBackAsync),
        (JourneyFeatures.SetLogging, Step13_LogWednesdayAsync),
        (JourneyFeatures.SetLogging, Step14_RegenerateAfterWednesdayStartsTomorrowAsync),
        (JourneyFeatures.Plans, Step15_RegenerateWithNothingLoggedStartsTodayAsync),
        (null, Step16_ASecondUserSeesNoneOfItAsync),
    ];

    /// <summary>Runs steps 1 to <paramref name="lastStep"/>, skipping steps whose feature is not built yet.</summary>
    public async Task RunThroughAsync(int lastStep)
    {
        var steps = Steps;
        for (var number = 1; number <= lastStep; number++)
        {
            var (needs, run) = steps[number - 1];
            if (JourneyFeatures.IsOn(needs))
            {
                await run();
            }
        }
    }

    // Week 1

    /// <summary>1. A new user signs up and sets their weight unit.</summary>
    private async Task Step01_SignUpAndSetWeightUnitAsync()
    {
        GoTo(week: 1, DayOfWeek.Monday, hour: 7);
        await User.SignUpAsync();
        Assert.Equal(HttpStatusCode.OK, await User.GetMeStatusAsync());

        await User.PutSettingsAsync(new UserSettingsDto(StartUnit, DistanceUnit.Miles));

        Assert.Equal(new UserSettingsDto(StartUnit, DistanceUnit.Miles), await User.GetSettingsAsync());
    }

    /// <summary>2. On Monday they create the plan (Muscle, Mon/Wed/Fri, dumbbells). It starts today.</summary>
    private async Task Step02_CreatePlanStartingTodayAsync()
    {
        GoTo(week: 1, DayOfWeek.Monday, hour: 8);

        var plan = await User.CreatePlanAsync(MuscleChoices);

        Assert.Equal(Week1Monday, StartsOn(plan));
        Assert.Equal("Muscle", plan.GetProperty("focus").GetString());
        _planId = plan.GetProperty("id").GetGuid();
        Assert.Equal(_planId, (await User.GetCurrentPlanAsync()).GetProperty("id").GetGuid());
    }

    /// <summary>3. Today is a full-body day: 5 exercises at 4 × 8–12, with no weights yet.</summary>
    private async Task Step03_TodayIsAFullBodyDayAsync()
    {
        GoTo(week: 1, DayOfWeek.Monday, hour: 9);

        var today = await User.GetTodayAsync();

        Assert.False(today.GetProperty("isRestDay").GetBoolean());
        Assert.Equal("Full body", today.GetProperty("name").GetString());
        var exercises = Exercises(today);
        Assert.Equal(ExercisesPerMuscleDay, exercises.Count);
        Assert.All(exercises, e =>
        {
            Assert.Equal(MuscleSets, e.GetProperty("sets").GetInt32());
            Assert.Equal(MuscleMinReps, e.GetProperty("minReps").GetInt32());
            Assert.Equal(MuscleMaxReps, e.GetProperty("maxReps").GetInt32());
            Assert.Equal(JsonValueKind.Null, e.GetProperty("weightLb").ValueKind);
        });
    }

    /// <summary>
    /// 4. For each exercise they enter a starting weight (20 lb or 10 kg) and log
    /// every set with one click at 12 reps, the top of the range. Bodyweight
    /// exercises take no weight.
    /// </summary>
    private Task Step04_LogEverySetWithOneClickAsync() =>
        LogWorkoutAsync(week: 1, DayOfWeek.Monday, missedRepsExercise: null);

    /// <summary>5. The day shows 20 of 20 sets done.</summary>
    private async Task Step05_DayShowsTwentyOfTwentySetsAsync()
    {
        GoTo(week: 1, DayOfWeek.Monday, hour: 19);

        var today = await User.GetTodayAsync();

        Assert.Equal(20, today.GetProperty("setsDone").GetInt32());
        Assert.Equal(20, today.GetProperty("setsTotal").GetInt32());
    }

    /// <summary>6. Tuesday is a rest day.</summary>
    private async Task Step06_TuesdayIsARestDayAsync()
    {
        GoTo(week: 1, DayOfWeek.Tuesday, hour: 9);

        var today = await User.GetTodayAsync();

        Assert.True(today.GetProperty("isRestDay").GetBoolean());
        Assert.Empty(Exercises(today));
    }

    /// <summary>
    /// 7. Wednesday and Friday are the same, except one exercise on Friday
    /// misses reps (12, 10, 9, 8). It is one with a weight that is also on
    /// Monday's plan day, so week 2 Monday can check it gets no suggestion.
    /// </summary>
    private async Task Step07_WednesdayAndFridayWithMissedRepsAsync()
    {
        await LogWorkoutAsync(week: 1, DayOfWeek.Wednesday, missedRepsExercise: null);

        GoTo(week: 1, DayOfWeek.Friday, hour: 9);
        var friday = Exercises(await User.GetTodayAsync()).Where(e => !IsBodyweight(e)).Select(Id).ToList();
        var monday = PlanDayExercises(await User.GetCurrentPlanAsync(), DayOfWeek.Monday);
        _missedRepsExercise = friday.First(monday.Contains);

        await LogWorkoutAsync(week: 1, DayOfWeek.Friday, _missedRepsExercise);
        Assert.Equal(20, (await User.GetTodayAsync()).GetProperty("setsDone").GetInt32());
    }

    /// <summary>8. The user logs out.</summary>
    private async Task Step08_LogOutAsync()
    {
        GoTo(week: 1, DayOfWeek.Friday, hour: 20);

        await User.LogOutAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, await User.GetMeStatusAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, await User.GetSettingsStatusAsync());
    }

    // Week 2

    /// <summary>9. On Monday the user logs back in. Their plan, logged sets and unit are all still there.</summary>
    private async Task Step09_LogBackInAndEverythingIsStillThereAsync()
    {
        GoTo(week: 2, DayOfWeek.Monday, hour: 7);

        await User.LogInAsync();

        Assert.Equal(HttpStatusCode.OK, await User.GetMeStatusAsync());
        Assert.Equal(StartUnit, (await User.GetSettingsAsync()).WeightUnit);

        if (JourneyFeatures.IsOn(JourneyFeatures.Plans))
        {
            Assert.Equal(_planId, (await User.GetCurrentPlanAsync()).GetProperty("id").GetGuid());
        }

        if (JourneyFeatures.IsOn(JourneyFeatures.SetLogging))
        {
            await AssertWeek1IsUnchangedAsync();
        }
    }

    /// <summary>
    /// 10. Weight suggestions (#27). Exercises where every rep was hit get a
    /// suggestion (lb: 20 → 22.5 / 25 lb; kg: round kg steps; bodyweight: 13 or
    /// 14 reps per set). The user takes the bigger step on one, chooses Stay on
    /// another and enters a custom weight with Other… on a third. The
    /// missed-reps exercise gets no suggestion and keeps its weight.
    /// </summary>
    /// <remarks>
    /// The chosen weight is simply the weight that gets logged (#27, "Data"), so
    /// this step only records the choices; step 11 logs them. Bodyweight
    /// exercises stay at 12 reps.
    /// </remarks>
    private async Task Step10_WeightSuggestionsAsync()
    {
        GoTo(week: 2, DayOfWeek.Monday, hour: 8);
        var exercises = Exercises(await User.GetTodayAsync());

        var missed = exercises.Single(e => e.GetProperty("exerciseId").GetGuid() == _missedRepsExercise);
        Assert.Equal(JsonValueKind.Null, missed.GetProperty("suggestion").ValueKind);
        Assert.True(missed.GetProperty("missedRepsLastTime").GetBoolean());
        Assert.Equal(_weightLbByExercise[_missedRepsExercise!.Value], missed.GetProperty("weightLb").GetDecimal());

        var withSuggestion = exercises.Where(e => e.GetProperty("suggestion").ValueKind != JsonValueKind.Null).ToList();
        Assert.Equal(exercises.Count - 1, withSuggestion.Count);
        foreach (var bodyweight in withSuggestion.Where(IsBodyweight))
        {
            var suggestion = bodyweight.GetProperty("suggestion");
            Assert.Equal(JsonValueKind.Null, suggestion.GetProperty("smallStepLb").ValueKind);
            Assert.Equal((13, 14), (suggestion.GetProperty("smallStepReps").GetInt32(), suggestion.GetProperty("biggerStepReps").GetInt32()));
        }

        var weighted = withSuggestion.Where(e => !IsBodyweight(e)).ToList();
        foreach (var exercise in weighted)
        {
            var suggestion = exercise.GetProperty("suggestion");
            Assert.Equal(StartingWeightLb, suggestion.GetProperty("lastWeightLb").GetDecimal());
            var small = suggestion.GetProperty("smallStepLb").GetDecimal();
            var bigger = suggestion.GetProperty("biggerStepLb").GetDecimal();
            if (StartUnit == WeightUnit.Lb)
            {
                Assert.Equal(22.5m, small);
                Assert.Equal(25m, bigger);
            }
            else
            {
                // Round kg steps: what the buttons show is a whole or half kilogram, above 10 kg.
                Assert.All([small, bigger], lb =>
                {
                    var kg = UnitConversion.ToDisplayWeight(lb, WeightUnit.Kg);
                    Assert.True(kg > 10m && kg % 0.5m == 0, $"{kg} kg is not a round kg step above 10 kg.");
                });
                Assert.True(bigger > small);
            }
        }

        // Bigger step on the first, Stay on the second, Other… on the third.
        Assert.True(weighted.Count >= 3, $"Monday has {weighted.Count} weighted exercises with a suggestion; the step needs 3.");
        _weightLbByExercise[Id(weighted[0])] = weighted[0].GetProperty("suggestion").GetProperty("biggerStepLb").GetDecimal();
        _weightLbByExercise[Id(weighted[1])] = weighted[1].GetProperty("suggestion").GetProperty("lastWeightLb").GetDecimal();
        _weightLbByExercise[Id(weighted[2])] = StartUnit == WeightUnit.Lb
            ? 27.5m
            : UnitConversion.ToStoredPounds(13m, WeightUnit.Kg);
    }

    /// <summary>11. They log Monday's sets at the new weights.</summary>
    private Task Step11_LogMondayAtTheNewWeightsAsync() =>
        LogWorkoutAsync(week: 2, DayOfWeek.Monday, missedRepsExercise: null);

    /// <summary>
    /// 12. They switch units (lb to kg, kg to lb), and back. Today this checks
    /// the setting. Once sets exist (#20) it also checks the logged weights:
    /// they are stored in pounds, are shown in the new unit with the agreed
    /// rounding, and are exactly the same after switching back (no drift).
    /// </summary>
    private async Task Step12_SwitchUnitsAndBackAsync()
    {
        GoTo(week: 2, DayOfWeek.Monday, hour: 20);
        var before = await User.GetSettingsAsync();
        Assert.Equal(StartUnit, before.WeightUnit);
        var mondayBefore = await TodayJsonIfLoggingIsOnAsync();

        await User.PutSettingsAsync(before with { WeightUnit = OtherUnit });

        Assert.Equal(before with { WeightUnit = OtherUnit }, await User.GetSettingsAsync());
        if (JourneyFeatures.IsOn(JourneyFeatures.SetLogging))
        {
            Assert.Equal(mondayBefore, await TodayJsonIfLoggingIsOnAsync());

            // Last week's starting weight in the new unit: 20 lb shows as 9.1 kg, 10 kg as 22 lb.
            var shown = UnitConversion.FormatWeight(StartingWeightLb, OtherUnit);
            Assert.Equal(StartUnit == WeightUnit.Lb ? "9.1 kg" : "22 lb", shown);
        }

        await User.PutSettingsAsync(before);

        Assert.Equal(before, await User.GetSettingsAsync());
        if (JourneyFeatures.IsOn(JourneyFeatures.SetLogging))
        {
            Assert.Equal(mondayBefore, await TodayJsonIfLoggingIsOnAsync());
            Assert.Equal(StartUnit == WeightUnit.Lb ? 20m : 10m, UnitConversion.ToDisplayWeight(StartingWeightLb, StartUnit));
        }
    }

    /// <summary>13. They log Wednesday's workout.</summary>
    private Task Step13_LogWednesdayAsync() =>
        LogWorkoutAsync(week: 2, DayOfWeek.Wednesday, missedRepsExercise: null);

    /// <summary>
    /// 14. After Wednesday's workout they regenerate the plan with Strength focus
    /// and the same days. Something was logged today, so the new plan starts
    /// tomorrow (#18). Week 1 and Monday/Wednesday of week 2 are unchanged, and
    /// Friday shows the new Strength day at 5 × 5.
    /// </summary>
    private async Task Step14_RegenerateAfterWednesdayStartsTomorrowAsync()
    {
        var wednesday = GoTo(week: 2, DayOfWeek.Wednesday, hour: 20);

        var plan = await User.RegeneratePlanAsync(StrengthChoices);

        Assert.Equal(wednesday.AddDays(1), StartsOn(plan));
        Assert.NotEqual(_planId, plan.GetProperty("id").GetGuid());
        _planId = plan.GetProperty("id").GetGuid();

        // Today stays on the old plan, with every set still logged.
        var today = await User.GetTodayAsync();
        Assert.Equal("Full body", today.GetProperty("name").GetString());
        Assert.Equal(20, today.GetProperty("setsDone").GetInt32());

        await AssertWeek1IsUnchangedAsync();
        if (JourneyFeatures.IsOn(JourneyFeatures.WeightSuggestions))
        {
            // Week 2 Monday is only logged by step 11 (#27).
            await AssertLoggedSetsAsync(week: 2, DayOfWeek.Monday);
        }

        await AssertLoggedSetsAsync(week: 2, DayOfWeek.Wednesday);

        GoTo(week: 2, DayOfWeek.Friday, hour: 7);
        var friday = await User.GetTodayAsync();
        Assert.False(friday.GetProperty("isRestDay").GetBoolean());
        Assert.All(Exercises(friday), e =>
        {
            Assert.Equal(5, e.GetProperty("sets").GetInt32());
            Assert.Equal(5, e.GetProperty("minReps").GetInt32());
            Assert.Equal(5, e.GetProperty("maxReps").GetInt32());
        });
    }

    /// <summary>15. Regenerating on a morning with nothing logged yet starts the new plan that same day.</summary>
    private async Task Step15_RegenerateWithNothingLoggedStartsTodayAsync()
    {
        var friday = GoTo(week: 2, DayOfWeek.Friday, hour: 7);

        var plan = await User.RegeneratePlanAsync(MuscleChoices);

        Assert.Equal(friday, StartsOn(plan));
        _planId = plan.GetProperty("id").GetGuid();
        Assert.Equal(_planId, (await User.GetCurrentPlanAsync()).GetProperty("id").GetGuid());
    }

    /// <summary>
    /// 16. A second user, signed up alongside, sees none of the first user's
    /// plans, sets or settings, and can't change them.
    /// </summary>
    private async Task Step16_ASecondUserSeesNoneOfItAsync()
    {
        var other = new JourneyDriver(_factory.CreateBrowserClient(), $"other-{Guid.NewGuid():N}@example.test");
        other.GoTo(Moment(week: 2, DayOfWeek.Friday, hour: 9), moveClock: null);
        await other.SignUpAsync();
        var mine = await User.GetSettingsAsync();

        // Settings: the other user gets the defaults, and their change leaves mine alone.
        Assert.Equal(new UserSettingsDto(WeightUnit.Lb, DistanceUnit.Miles), await other.GetSettingsAsync());
        await other.PutSettingsAsync(new UserSettingsDto(OtherUnit, DistanceUnit.Km));
        Assert.Equal(mine, await User.GetSettingsAsync());

        if (JourneyFeatures.IsOn(JourneyFeatures.Plans))
        {
            Assert.Equal(HttpStatusCode.NotFound, await other.GetCurrentPlanStatusAsync());
            await other.CreatePlanAsync(StrengthChoices);
            Assert.Equal(_planId, (await User.GetCurrentPlanAsync()).GetProperty("id").GetGuid());
        }

        if (JourneyFeatures.IsOn(JourneyFeatures.SetLogging))
        {
            // They can't read, edit, delete or reuse the ID of my sets, and can't log to my plan.
            var (setId, reps, weightLb) = _setsByDay[Week1Monday].First(s => s.WeightLb is not null);
            Assert.Equal(HttpStatusCode.NotFound, await other.GetSetStatusAsync(setId));
            Assert.Equal(HttpStatusCode.NotFound, await other.EditSetStatusAsync(setId, reps + 1, weightLb + 5));
            Assert.Equal(HttpStatusCode.NotFound, await other.DeleteSetStatusAsync(setId));
            var myFriday = Exercises(await User.GetTodayAsync()).First(e => !IsBodyweight(e));
            Assert.Equal(
                HttpStatusCode.Conflict,
                await other.LogSetStatusAsync(setId, myFriday.GetProperty("plannedExerciseId").GetGuid(), 1, 1m));
            Assert.Equal(
                HttpStatusCode.NotFound,
                await other.LogSetStatusAsync(Guid.NewGuid(), myFriday.GetProperty("plannedExerciseId").GetGuid(), 1, 1m));
            Assert.Empty(await other.GetSetsOnAsync(Week1Monday));

            await AssertWeek1IsUnchangedAsync();
        }
    }

    // Helpers

    private DateOnly GoTo(int week, DayOfWeek day, int hour)
    {
        var moment = Moment(week, day, hour);
        User.GoTo(moment, _moveClock);
        return DateOnly.FromDateTime(moment.DateTime);
    }

    /// <summary>The moment (UTC) of a day in the journey; weeks start on Monday.</summary>
    private DateTimeOffset Moment(int week, DayOfWeek day, int hour)
    {
        var daysAfterMonday = ((int)day + 6) % 7;
        var date = Week1Monday.AddDays(((week - 1) * 7) + daysAfterMonday);
        return new DateTimeOffset(date.ToDateTime(new TimeOnly(hour, 0)), TimeSpan.Zero);
    }

    /// <summary>
    /// Logs every set of a training day with one click at 12 reps. An exercise
    /// with no weight yet gets the starting weight; one with a weight keeps it.
    /// Exercises that lift no weight are logged with no weight.
    /// </summary>
    private async Task LogWorkoutAsync(int week, DayOfWeek day, Guid? missedRepsExercise)
    {
        var date = GoTo(week, day, hour: 18);
        var logged = new List<(Guid, int, decimal?)>();

        foreach (var exercise in Exercises(await User.GetTodayAsync()))
        {
            var exerciseId = exercise.GetProperty("exerciseId").GetGuid();
            decimal? weightLb = null;
            if (!IsBodyweight(exercise))
            {
                weightLb = _weightLbByExercise.TryGetValue(exerciseId, out var known) ? known : StartingWeightLb;
                _weightLbByExercise[exerciseId] = weightLb.Value;
            }

            for (var set = 0; set < MuscleSets; set++)
            {
                var reps = exerciseId == missedRepsExercise ? MissedReps[set] : MuscleMaxReps;
                var setId = await User.LogSetAsync(exercise.GetProperty("plannedExerciseId").GetGuid(), reps, weightLb);
                logged.Add((setId, reps, weightLb));
            }
        }

        _setsByDay[date] = logged;
    }

    private async Task AssertWeek1IsUnchangedAsync()
    {
        await AssertLoggedSetsAsync(week: 1, DayOfWeek.Monday);
        await AssertLoggedSetsAsync(week: 1, DayOfWeek.Wednesday);
        await AssertLoggedSetsAsync(week: 1, DayOfWeek.Friday);
    }

    /// <summary>
    /// Reads the sets of an earlier training day (the API reads any date, so the
    /// user's day doesn't move) and checks every set logged that day is still
    /// there, unchanged, and nothing else is.
    /// </summary>
    private async Task AssertLoggedSetsAsync(int week, DayOfWeek day)
    {
        var date = DateOnly.FromDateTime(Moment(week, day, hour: 21).DateTime);
        var shown = (await User.GetSetsOnAsync(date)).OrderBy(s => s.SetId).ToList();

        Assert.Equal(_setsByDay[date].OrderBy(s => s.SetId).ToList(), shown);
    }

    private async Task<string?> TodayJsonIfLoggingIsOnAsync() =>
        JourneyFeatures.IsOn(JourneyFeatures.SetLogging) ? (await User.GetTodayAsync()).GetRawText() : null;

    private static List<JsonElement> Exercises(JsonElement today) =>
        [.. today.GetProperty("exercises").EnumerateArray()];

    private static HashSet<Guid> PlanDayExercises(JsonElement plan, DayOfWeek day) =>
        [.. plan.GetProperty("days").EnumerateArray()
            .Where(d => d.GetProperty("dayOfWeek").GetString() == day.ToString())
            .SelectMany(d => d.GetProperty("exercises").EnumerateArray())
            .Select(e => e.GetProperty("exerciseId").GetGuid())];

    private static DateOnly StartsOn(JsonElement plan) =>
        DateOnly.Parse(plan.GetProperty("startsOn").GetString()!, CultureInfo.InvariantCulture);

    private static Guid Id(JsonElement exercise) => exercise.GetProperty("exerciseId").GetGuid();

    /// <summary>
    /// True for an exercise of today's workout that lifts no weight: no
    /// equipment, or only a bench, rack or pull-up bar. Its sets are logged with no weight.
    /// </summary>
    private static bool IsBodyweight(JsonElement exercise) =>
        !EquipmentNeeds.UsesWeight(exercise.GetProperty("equipment").EnumerateArray().Select(e => Enum.Parse<Equipment>(e.GetString()!)));
}
