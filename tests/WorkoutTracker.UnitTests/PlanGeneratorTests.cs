using WorkoutTracker.Api.Data.Seed;
using WorkoutTracker.Api.Services.Planning;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.UnitTests;

public class PlanGeneratorTests
{
    private static readonly DayOfWeek[] MonWedFri = [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday];

    private static readonly Equipment[] EverythingAvailable =
        [Equipment.Dumbbell, Equipment.Barbell, Equipment.Kettlebell, Equipment.Machine, Equipment.Cable, Equipment.ResistanceBand];

    /// <summary>The setup from #41: dumbbells, a barbell and a bench; no squat rack, pull-up bar or cable.</summary>
    private static readonly Equipment[] MaintainersSetup = [Equipment.Dumbbell, Equipment.Barbell, Equipment.Bench];

    private static readonly string[] DumbbellQuads = ["Goblet squat", "Dumbbell lunge"];

    private static readonly string[] DumbbellChest = ["Dumbbell bench press", "Incline dumbbell press", "Dumbbell floor press"];

    private static readonly int[] SnapshotSeeds = [0, 1, 5];

    private readonly PlanGenerator _generator = new();

    // ---- Sets, reps and exercises per day by focus ----

    [Theory]
    [InlineData(PlanFocus.Strength, 5, 5)]
    [InlineData(PlanFocus.Muscle, 4, 8)]
    [InlineData(PlanFocus.Endurance, 3, 15)]
    [InlineData(PlanFocus.General, 3, 10)]
    public void EveryExercise_HasTheFocusSetsAndLowEndOfReps(PlanFocus focus, int sets, int reps)
    {
        var plan = Generate(focus, MonWedFri, EverythingAvailable, BigLibrary());

        var all = plan.Days.SelectMany(d => d.Exercises).ToList();
        Assert.NotEmpty(all);
        Assert.All(all, e =>
        {
            Assert.Equal(sets, e.Sets);
            Assert.Equal(reps, e.Reps);
        });
    }

    [Theory]
    [InlineData(PlanFocus.Strength, 5, 5, "5")]
    [InlineData(PlanFocus.Muscle, 8, 12, "8–12")]
    [InlineData(PlanFocus.Endurance, 15, 20, "15–20")]
    [InlineData(PlanFocus.General, 10, 10, "10")]
    public void RepRange_ComesFromTheFocus(PlanFocus focus, int low, int high, string shown)
    {
        var range = PlanRules.RepRangeFor(focus);

        Assert.Equal(new RepRange(low, high), range);
        Assert.Equal(shown, range.ToString());
    }

    [Theory]
    [InlineData(PlanFocus.Strength, 4)]
    [InlineData(PlanFocus.Muscle, 5)]
    [InlineData(PlanFocus.General, 5)]
    [InlineData(PlanFocus.Endurance, 6)]
    public void EveryDay_HasTheFocusNumberOfExercises(PlanFocus focus, int perDay)
    {
        foreach (var days in DaySetsForEachCount())
        {
            var plan = Generate(focus, days, EverythingAvailable, BigLibrary());

            Assert.All(plan.Days, d => Assert.Equal(perDay, d.Exercises.Count));
        }
    }

    [Fact]
    public void Exercises_AreNumberedFromOneInOrder()
    {
        var plan = Generate(PlanFocus.Endurance, MonWedFri, EverythingAvailable, BigLibrary());

        Assert.All(plan.Days, d => Assert.Equal(Enumerable.Range(1, d.Exercises.Count), d.Exercises.Select(e => e.Order)));
    }

    [Fact]
    public void StartingWeight_IsAlwaysEmpty()
    {
        var plan = Generate(PlanFocus.Strength, MonWedFri, EverythingAvailable, BigLibrary());

        Assert.All(plan.Days.SelectMany(d => d.Exercises), e => Assert.Null(e.WeightLb));
    }

    [Fact]
    public void Plan_RecordsFocusAndDaysPerWeek()
    {
        var plan = Generate(PlanFocus.Muscle, MonWedFri, EverythingAvailable, BigLibrary());

        Assert.Equal(PlanFocus.Muscle, plan.Focus);
        Assert.Equal(3, plan.DaysPerWeek);
    }

    // ---- Split by number of training days ----

    [Theory]
    [InlineData(2, new[] { "Full body", "Full body" })]
    [InlineData(3, new[] { "Full body", "Full body", "Full body" })]
    [InlineData(4, new[] { "Upper body", "Lower body", "Upper body", "Lower body" })]
    [InlineData(5, new[] { "Push", "Pull", "Legs", "Push", "Pull" })]
    [InlineData(6, new[] { "Push", "Pull", "Legs", "Push", "Pull", "Legs" })]
    public void Split_DependsOnHowManyDaysArePicked(int dayCount, string[] names)
    {
        var days = DaySetsForEachCount().Single(d => d.Length == dayCount);

        var plan = Generate(PlanFocus.General, days, EverythingAvailable, BigLibrary());

        Assert.Equal(names, plan.Days.Select(d => d.Name));
    }

    [Theory]
    [InlineData("Full body", new[] { MuscleGroup.Quads, MuscleGroup.Chest, MuscleGroup.Lats, MuscleGroup.UpperBack, MuscleGroup.Hamstrings, MuscleGroup.Glutes, MuscleGroup.Shoulders, MuscleGroup.Core, MuscleGroup.FullBody })]
    [InlineData("Upper body", new[] { MuscleGroup.Chest, MuscleGroup.Lats, MuscleGroup.UpperBack, MuscleGroup.Shoulders, MuscleGroup.Biceps, MuscleGroup.Triceps })]
    [InlineData("Lower body", new[] { MuscleGroup.Quads, MuscleGroup.Hamstrings, MuscleGroup.Glutes, MuscleGroup.Calves, MuscleGroup.Core, MuscleGroup.LowerBack, MuscleGroup.Adductors })]
    [InlineData("Push", new[] { MuscleGroup.Chest, MuscleGroup.Shoulders, MuscleGroup.Triceps })]
    [InlineData("Pull", new[] { MuscleGroup.Lats, MuscleGroup.UpperBack, MuscleGroup.Biceps, MuscleGroup.Forearms })]
    [InlineData("Legs", new[] { MuscleGroup.Quads, MuscleGroup.Hamstrings, MuscleGroup.Glutes, MuscleGroup.Calves, MuscleGroup.Core, MuscleGroup.LowerBack, MuscleGroup.Adductors })]
    public void EachDayType_OnlyTrainsItsMuscles(string dayName, MuscleGroup[] allowed)
    {
        var library = BigLibrary();
        var byId = library.ToDictionary(e => e.Id);
        var plans = DaySetsForEachCount()
            .SelectMany(days => Enum.GetValues<PlanFocus>().Select(f => Generate(f, days, EverythingAvailable, library)));

        var daysOfType = plans.SelectMany(p => p.Days).Where(d => d.Name == dayName).ToList();

        Assert.NotEmpty(daysOfType);
        Assert.All(daysOfType.SelectMany(d => d.Exercises), e => Assert.Contains(byId[e.ExerciseId].MuscleGroup, allowed));
    }

    [Fact]
    public void FirstMusclesOfTheDay_FollowTheSlotOrder()
    {
        var library = BigLibrary();
        var byId = library.ToDictionary(e => e.Id);

        var plan = Generate(PlanFocus.Muscle, [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Friday], EverythingAvailable, library);

        var upper = plan.Days[0];
        Assert.Equal(
            [MuscleGroup.Chest, MuscleGroup.Lats, MuscleGroup.Shoulders, MuscleGroup.Biceps, MuscleGroup.Triceps],
            upper.Exercises.Select(e => byId[e.ExerciseId].MuscleGroup));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    public void SplitFor_RejectsCountsOutsideTwoToSix(int days)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PlanRules.SplitFor(days));
    }

    // ---- Picked weekdays ----

    [Fact]
    public void PickedWeekdays_BecomePlanDays_MondayFirst()
    {
        DayOfWeek[] picked = [DayOfWeek.Sunday, DayOfWeek.Thursday, DayOfWeek.Monday, DayOfWeek.Tuesday];

        var plan = Generate(PlanFocus.General, picked, EverythingAvailable, BigLibrary());

        Assert.Equal(
            [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Sunday],
            plan.Days.Select(d => d.DayOfWeek));
        Assert.Equal(["Upper body", "Lower body", "Upper body", "Lower body"], plan.Days.Select(d => d.Name));
    }

    [Theory]
    [InlineData(new DayOfWeek[0])]
    [InlineData(new[] { DayOfWeek.Monday })]
    [InlineData(new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday })]
    public void TooFewOrTooManyDays_IsAnError(DayOfWeek[] days)
    {
        var result = _generator.Generate(new PlanRequest(PlanFocus.General, days, EverythingAvailable), BigLibrary());

        Assert.False(result.Succeeded);
        Assert.Null(result.Plan);
        Assert.Contains("Pick between 2 and 6 training days.", result.Errors);
    }

    [Fact]
    public void DuplicateDays_IsAnError()
    {
        DayOfWeek[] days = [DayOfWeek.Monday, DayOfWeek.Monday, DayOfWeek.Wednesday];

        var result = _generator.Generate(new PlanRequest(PlanFocus.General, days, EverythingAvailable), BigLibrary());

        Assert.False(result.Succeeded);
        Assert.Contains("Each training day can only be picked once.", result.Errors);
    }

    [Fact]
    public void UnknownWeekdayFocusOrEquipment_AreErrors()
    {
        var request = new PlanRequest((PlanFocus)99, [DayOfWeek.Monday, (DayOfWeek)9], [(Equipment)42]);

        var result = _generator.Generate(request, BigLibrary());

        Assert.False(result.Succeeded);
        Assert.Contains("Pick a focus: Strength, Muscle, Endurance or General.", result.Errors);
        Assert.Contains("One of the training days is not a day of the week.", result.Errors);
        Assert.Contains("One of the equipment choices is not recognized.", result.Errors);
    }

    [Fact]
    public void NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => _generator.Generate(null!, BigLibrary()));
        Assert.Throws<ArgumentNullException>(() =>
            _generator.Generate(new PlanRequest(PlanFocus.General, MonWedFri, []), null!));
    }

    // ---- Equipment and which exercises are used ----

    [Fact]
    public void OnlyExercisesForPickedEquipmentOrBodyweight_AreUsed()
    {
        var library = BigLibrary();
        var byId = library.ToDictionary(e => e.Id);

        var plan = Generate(PlanFocus.Endurance, MonWedFri, [Equipment.Dumbbell], library);

        var used = plan.Days.SelectMany(d => d.Exercises).SelectMany(e => Needs(byId[e.ExerciseId])).ToHashSet();
        Assert.Equal([Equipment.Dumbbell], used);
    }

    [Fact]
    public void Bodyweight_IsAllowedWhenNoEquipmentIsPicked()
    {
        var library = BigLibrary();
        var byId = library.ToDictionary(e => e.Id);

        var plan = Generate(PlanFocus.General, MonWedFri, [], library);

        var all = plan.Days.SelectMany(d => d.Exercises).ToList();
        Assert.NotEmpty(all);
        Assert.All(all, e => Assert.Empty(byId[e.ExerciseId].Equipment));
    }

    [Fact]
    public void PickedEquipment_IsUsedBeforeBodyweight_InEverySlotThatHasSome()
    {
        // #39: with the seeded library and dumbbells, every slot that has a
        // dumbbell exercise takes one. The first round of slots is checked,
        // where exercise N of the day fills the Nth slot that has anything
        // usable (a slot with nothing usable is skipped, for example lats
        // without a bench or pull-up bar).
        var library = ExerciseSeed.Library;
        var byId = library.ToDictionary(e => e.Id);
        var usable = library
            .Where(e => e.Kind == ExerciseKind.Strength && Needs(e).All(x => x == Equipment.Dumbbell))
            .ToList();
        var checkedSlots = 0;

        foreach (var focus in Enum.GetValues<PlanFocus>())
        {
            foreach (var days in DaySetsForEachCount())
            {
                var plan = Generate(focus, days, [Equipment.Dumbbell], library);
                var split = PlanRules.SplitFor(days.Length);

                for (var d = 0; d < plan.Days.Count; d++)
                {
                    var slots = PlanRules.MuscleSlotsFor(split[d])
                        .Where(muscles => usable.Any(e => muscles.Contains(e.MuscleGroup)))
                        .ToList();
                    var exercises = plan.Days[d].Exercises.OrderBy(e => e.Order).ToList();
                    for (var slot = 0; slot < Math.Min(slots.Count, exercises.Count); slot++)
                    {
                        var exercise = byId[exercises[slot].ExerciseId];
                        Assert.Contains(exercise.MuscleGroup, slots[slot]);

                        var slotHasDumbbell = usable.Any(e => Needs(e).Length > 0 && slots[slot].Contains(e.MuscleGroup));
                        Equipment[] expected = slotHasDumbbell ? [Equipment.Dumbbell] : [];
                        Assert.True(
                            expected.SequenceEqual(Needs(exercise)),
                            $"{focus}, {days.Length} days, {plan.Days[d].Name} slot {slot + 1}: "
                            + $"expected {EquipmentNeeds.Label(expected)} but got {exercise.Name}.");
                        checkedSlots++;
                    }
                }
            }
        }

        Assert.True(checkedSlots > 100);
    }

    [Fact]
    public void MuscleThreeDaysWithDumbbells_UsesDumbbellsWhereverTheLibraryHasThem()
    {
        // The example from #39 and its PR. Before #39, Monday was:
        // Bodyweight squat, Decline push-up, Dumbbell bent-over row,
        // Bodyweight single-leg Romanian deadlift, Dumbbell lateral raise.
        // #41 added dumbbell exercises for quads and chest, so with no bench
        // those slots now take the lunge and the floor press.
        var names = ExerciseSeed.Library.ToDictionary(e => e.Id, e => e.Name);

        var plan = Generate(PlanFocus.Muscle, MonWedFri, [Equipment.Dumbbell], ExerciseSeed.Library);

        Assert.Equal(
            [
                "Dumbbell lunge",
                "Dumbbell floor press",
                "Dumbbell bent-over row",
                "Dumbbell Romanian deadlift",
                "Dumbbell lateral raise",
            ],
            plan.Days[0].Exercises.OrderBy(e => e.Order).Select(e => names[e.ExerciseId]));
    }

    [Fact]
    public void Bodyweight_FillsASlot_OnlyWhenNoEquipmentExerciseIsLeftForIt()
    {
        // Quads has no dumbbell exercise, so it falls back to bodyweight. Chest
        // takes the dumbbell press first; when the slot comes round again, the
        // press is already in the day, so the push-up fills it.
        List<Exercise> library =
        [
            NewExercise("A push-up", MuscleGroup.Chest, Equipment.None),
            NewExercise("Dumbbell press", MuscleGroup.Chest, Equipment.Dumbbell),
            NewExercise("Barbell press", MuscleGroup.Chest, Equipment.Barbell),
            NewExercise("Squat", MuscleGroup.Quads, Equipment.None),
        ];
        var names = library.ToDictionary(e => e.Id, e => e.Name);

        var plan = Generate(PlanFocus.Strength, MonWedFri, [Equipment.Dumbbell], library);

        Assert.All(plan.Days, d => Assert.Equal(
            ["Squat", "Dumbbell press", "A push-up"],
            d.Exercises.OrderBy(e => e.Order).Select(e => names[e.ExerciseId])));
    }

    [Fact]
    public void NoEquipment_GivesTheSamePlansAsBeforeTheEquipmentRule()
    {
        // #39 must not change bodyweight-only plans. This snapshot was taken
        // from the #17 generator: the seeded library, every focus, 2 to 6 days
        // and three seeds. #41 retook it on purpose: pull-ups, chin-ups,
        // negative pull-ups and dead hangs now need a pull-up bar, and four
        // no-equipment pull exercises took their place.
        var expected = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "PlanSnapshots", "bodyweight-only-plans.txt"));
        var names = ExerciseSeed.Library.ToDictionary(e => e.Id, e => e.Name);

        var actual = new List<string>();
        foreach (var focus in Enum.GetValues<PlanFocus>())
        {
            foreach (var days in DaySetsForEachCount())
            {
                foreach (var seed in SnapshotSeeds)
                {
                    var plan = _generator.Generate(new PlanRequest(focus, days, [], seed), ExerciseSeed.Library).Plan!;
                    actual.Add(
                        $"{focus} | {days.Length} days | seed {seed} | "
                        + string.Join(" / ", plan.Days.Select(d =>
                            $"{d.DayOfWeek} {d.Name}: "
                            + string.Join(", ", d.Exercises.OrderBy(e => e.Order).Select(e => names[e.ExerciseId])))));
                }
            }
        }

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void AnExerciseIsOnlyUsed_WhenTheUserHasAllOfItsItems()
    {
        // #41: Barbell + Squat rack needs both; Barbell alone is not enough.
        List<Exercise> library =
        [
            NewExercise("Back squat", MuscleGroup.Quads, Equipment.Barbell, Equipment.SquatRack),
            NewExercise("Bench press", MuscleGroup.Chest, Equipment.Barbell, Equipment.Bench),
            NewExercise("Deadlift", MuscleGroup.Hamstrings, Equipment.Barbell),
            NewExercise("Squat", MuscleGroup.Quads),
            NewExercise("Push-up", MuscleGroup.Chest),
        ];
        var names = library.ToDictionary(e => e.Id, e => e.Name);

        string[] Day(params Equipment[] has) =>
            [.. Generate(PlanFocus.Strength, MonWedFri, has, library).Days[0].Exercises.OrderBy(e => e.Order).Select(e => names[e.ExerciseId])];

        Assert.Equal(["Squat", "Push-up", "Deadlift"], Day(Equipment.Barbell));
        Assert.Equal(["Squat", "Bench press", "Deadlift", "Push-up"], Day(Equipment.Barbell, Equipment.Bench));
        Assert.Equal(["Back squat", "Push-up", "Deadlift", "Squat"], Day(Equipment.Barbell, Equipment.SquatRack));
        Assert.Equal(["Squat", "Push-up"], Day(Equipment.Bench, Equipment.SquatRack));
    }

    [Fact]
    public void MaintainersSetup_NeverGetsBackSquatsOrPullUpBarExercises()
    {
        // #41: dumbbells, a barbell and a bench, but no squat rack or pull-up bar.
        var library = ExerciseSeed.Library;
        var byId = library.ToDictionary(e => e.Id);
        var used = new HashSet<string>();

        foreach (var focus in Enum.GetValues<PlanFocus>())
        {
            foreach (var days in DaySetsForEachCount())
            {
                foreach (var seed in SnapshotSeeds)
                {
                    var plan = _generator.Generate(new PlanRequest(focus, days, MaintainersSetup, seed), library).Plan!;
                    foreach (var exercise in plan.Days.SelectMany(d => d.Exercises).Select(e => byId[e.ExerciseId]))
                    {
                        Assert.DoesNotContain(Equipment.SquatRack, Needs(exercise));
                        Assert.DoesNotContain(Equipment.PullUpBar, Needs(exercise));
                        Assert.Subset(MaintainersSetup.ToHashSet(), Needs(exercise).ToHashSet());
                        used.Add(exercise.Name);
                    }
                }
            }
        }

        Assert.DoesNotContain("Barbell back squat", used);
        Assert.DoesNotContain("Pull-up", used);
        Assert.DoesNotContain("Chin-up", used);
        Assert.DoesNotContain("Negative pull-up", used);
        Assert.DoesNotContain("Dead hang", used);

        // The bench opens up exercises that need two items.
        Assert.Contains("Barbell bench press", used);
        Assert.Contains("Incline dumbbell press", used);
        Assert.Contains("Dumbbell pullover", used);
    }

    [Fact]
    public void DumbbellsAndBench_FillChestWithBenchPressesAndQuadsWithGobletSquatsOrLunges()
    {
        // #41: full-body days fill slot 1 with quads and slot 2 with chest. With
        // dumbbells and a bench, those slots never fall back to bodyweight, and
        // over a week the chest slot uses both bench presses (the floor press,
        // which needs no bench, takes its turn too).
        var names = ExerciseSeed.Library.ToDictionary(e => e.Id, e => e.Name);

        foreach (var seed in SnapshotSeeds)
        {
            var plan = _generator.Generate(
                new PlanRequest(PlanFocus.Strength, MonWedFri, [Equipment.Dumbbell, Equipment.Bench], seed),
                ExerciseSeed.Library).Plan!;
            var days = plan.Days.Select(d => d.Exercises.OrderBy(e => e.Order).Select(e => names[e.ExerciseId]).ToList()).ToList();

            Assert.All(days, d => Assert.Contains(d[0], DumbbellQuads));
            Assert.All(days, d => Assert.Contains(d[1], DumbbellChest));
            Assert.Contains("Dumbbell bench press", days.Select(d => d[1]));
            Assert.Contains("Incline dumbbell press", days.Select(d => d[1]));
        }
    }

    [Fact]
    public void OnlyApprovedStrengthExercises_AreUsed()
    {
        var library = BigLibrary();
        // Ones that must never be picked, named to sort first so they would win otherwise.
        foreach (var muscle in Enum.GetValues<MuscleGroup>())
        {
            library.Add(NewExercise($"0 pending {muscle}", muscle, Equipment.None, status: ExerciseStatus.Pending));
            library.Add(NewExercise($"0 rejected {muscle}", muscle, Equipment.None, status: ExerciseStatus.Rejected));
            library.Add(NewExercise($"0 cardio {muscle}", muscle, Equipment.None, kind: ExerciseKind.Cardio));
        }

        var byId = library.ToDictionary(e => e.Id);

        foreach (var days in DaySetsForEachCount())
        {
            var plan = Generate(PlanFocus.Endurance, days, EverythingAvailable, library);

            Assert.All(plan.Days.SelectMany(d => d.Exercises), e =>
            {
                var exercise = byId[e.ExerciseId];
                Assert.Equal(ExerciseStatus.Approved, exercise.Status);
                Assert.Equal(ExerciseKind.Strength, exercise.Kind);
            });
        }
    }

    // ---- Variety and determinism ----

    [Fact]
    public void NoExerciseRepeats_WithinADay()
    {
        foreach (var days in DaySetsForEachCount())
        {
            foreach (var focus in Enum.GetValues<PlanFocus>())
            {
                var plan = Generate(focus, days, [Equipment.Dumbbell], BigLibrary());

                Assert.All(plan.Days, d =>
                    Assert.Equal(d.Exercises.Count, d.Exercises.Select(e => e.ExerciseId).Distinct().Count()));
            }
        }
    }

    [Fact]
    public void NoExerciseRepeats_WithinADay_EvenWhenTheLibraryIsSmall()
    {
        // Push has 3 muscle slots but Endurance wants 6 exercises: slots are reused.
        List<Exercise> library =
        [
            NewExercise("Bench press", MuscleGroup.Chest, Equipment.Barbell),
            NewExercise("Push-up", MuscleGroup.Chest, Equipment.None),
            NewExercise("Overhead press", MuscleGroup.Shoulders, Equipment.Barbell),
            NewExercise("Dip", MuscleGroup.Triceps, Equipment.None),
            NewExercise("Row", MuscleGroup.Lats, Equipment.None),
            NewExercise("Squat", MuscleGroup.Quads, Equipment.None),
        ];

        var plan = Generate(PlanFocus.Endurance, FiveDays(), EverythingAvailable, library);

        var push = plan.Days[0];
        Assert.Equal("Push", push.Name);
        Assert.Equal(4, push.Exercises.Count);
        Assert.Equal(4, push.Exercises.Select(e => e.ExerciseId).Distinct().Count());
    }

    [Fact]
    public void DaysOfTheSameType_UseDifferentExercises_WhenTheLibraryAllows()
    {
        var plan = Generate(PlanFocus.Strength, MonWedFri, EverythingAvailable, BigLibrary());

        var dayOne = plan.Days[0].Exercises.Select(e => e.ExerciseId).ToHashSet();
        var dayTwo = plan.Days[1].Exercises.Select(e => e.ExerciseId).ToHashSet();
        var dayThree = plan.Days[2].Exercises.Select(e => e.ExerciseId).ToHashSet();
        Assert.Empty(dayOne.Intersect(dayTwo));
        Assert.Empty(dayTwo.Intersect(dayThree));
    }

    [Fact]
    public void DaysOfTheSameType_RepeatExercises_WhenTheLibraryIsSmall()
    {
        // One exercise per full-body muscle slot: every day must reuse them.
        List<Exercise> library =
        [
            NewExercise("Squat", MuscleGroup.Quads, Equipment.None),
            NewExercise("Push-up", MuscleGroup.Chest, Equipment.None),
            NewExercise("Row", MuscleGroup.Lats, Equipment.None),
            NewExercise("Glute bridge", MuscleGroup.Glutes, Equipment.None),
        ];

        var plan = Generate(PlanFocus.Strength, MonWedFri, [], library);

        Assert.All(plan.Days, d => Assert.Equal(4, d.Exercises.Count));
        Assert.Equal(plan.Days[0].Exercises.Select(e => e.ExerciseId), plan.Days[2].Exercises.Select(e => e.ExerciseId));
    }

    [Fact]
    public void SameInputs_GiveTheSamePlan_WhateverOrderTheLibraryIsIn()
    {
        var library = BigLibrary();
        var reversed = Enumerable.Reverse(library).ToList();
        DayOfWeek[] days = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Friday, DayOfWeek.Saturday];

        var first = Generate(PlanFocus.Muscle, days, [Equipment.Dumbbell, Equipment.Cable], library);
        var second = Generate(PlanFocus.Muscle, days, [Equipment.Cable, Equipment.Dumbbell], library);
        var third = Generate(PlanFocus.Muscle, Enumerable.Reverse(days).ToArray(), [Equipment.Dumbbell, Equipment.Cable], reversed);

        Assert.Equal(Describe(first), Describe(second));
        Assert.Equal(Describe(first), Describe(third));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(-7)]
    public void SameInputsAndSeed_GiveTheSamePlan_WithPickedEquipment(int seed)
    {
        var reversed = ExerciseSeed.Library.Reverse().ToList();
        var request = new PlanRequest(PlanFocus.Endurance, FiveDays(), [Equipment.Dumbbell, Equipment.ResistanceBand], seed);

        var first = _generator.Generate(request, ExerciseSeed.Library).Plan!;
        var again = _generator.Generate(request, ExerciseSeed.Library).Plan!;
        var shuffled = _generator.Generate(
            request with { Equipment = [Equipment.ResistanceBand, Equipment.Dumbbell], TrainingDays = [.. FiveDays().Reverse()] },
            reversed).Plan!;

        Assert.Equal(Describe(first), Describe(again));
        Assert.Equal(Describe(first), Describe(shuffled));
    }

    [Fact]
    public void ADifferentSeed_GivesADifferentButRepeatablePlan()
    {
        var library = BigLibrary();
        var request = new PlanRequest(PlanFocus.General, MonWedFri, EverythingAvailable, Seed: 1);

        var seedZero = Generate(PlanFocus.General, MonWedFri, EverythingAvailable, library);
        var seedOne = _generator.Generate(request, library).Plan!;
        var seedOneAgain = _generator.Generate(request, library).Plan!;
        var negativeSeed = _generator.Generate(request with { Seed = -7 }, library);

        Assert.NotEqual(Describe(seedZero), Describe(seedOne));
        Assert.Equal(Describe(seedOne), Describe(seedOneAgain));
        Assert.True(negativeSeed.Succeeded);
    }

    // ---- Too few exercises ----

    [Fact]
    public void TooFewMatchingExercises_GivesShorterDays_NotAnError()
    {
        List<Exercise> library =
        [
            NewExercise("Push-up", MuscleGroup.Chest, Equipment.None),
            NewExercise("Squat", MuscleGroup.Quads, Equipment.None),
        ];

        var result = _generator.Generate(new PlanRequest(PlanFocus.Endurance, MonWedFri, []), library);

        Assert.True(result.Succeeded);
        Assert.Empty(result.Errors);
        Assert.All(result.Plan!.Days, d => Assert.Equal(2, d.Exercises.Count));
    }

    [Fact]
    public void ADayWithNoMatchingExercises_IsAnError()
    {
        // Only lower-body exercises: the upper-body days have nothing to use.
        List<Exercise> library =
        [
            NewExercise("Squat", MuscleGroup.Quads, Equipment.None),
            NewExercise("Lunge", MuscleGroup.Glutes, Equipment.None),
        ];
        DayOfWeek[] days = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Friday];

        var result = _generator.Generate(new PlanRequest(PlanFocus.General, days, []), library);

        Assert.False(result.Succeeded);
        Assert.Null(result.Plan);
        Assert.Equal(2, result.Errors.Count);
        Assert.Contains("No exercises match the Upper body day on Monday with the equipment picked. Add more equipment.", result.Errors);
    }

    [Fact]
    public void AnEmptyLibrary_IsAnError()
    {
        var result = _generator.Generate(new PlanRequest(PlanFocus.General, MonWedFri, EverythingAvailable), []);

        Assert.False(result.Succeeded);
        Assert.Equal(3, result.Errors.Count);
    }

    // ---- The real seeded library ----

    [Fact]
    public void SeededLibrary_FillsEveryDay_ForBodyweightDumbbellsAllEquipmentAndTheMaintainersSetup()
    {
        // The seed list has at least 6 bodyweight exercises for push and pull
        // days (none of them needing a pull-up bar), so every focus, day count
        // and equipment choice gets full days, with bodyweight filling in where
        // the picked equipment runs out. "Maintainer's setup" is the one from #41.
        var equipmentOptions = new (string Name, Equipment[] Equipment)[]
        {
            ("bodyweight", []),
            ("dumbbells only", [Equipment.Dumbbell]),
            ("all equipment", EverythingAvailable),
            ("maintainer's setup", MaintainersSetup),
        };

        var shortDays = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var focus in Enum.GetValues<PlanFocus>())
        {
            var perDay = PlanRules.ExercisesPerDayFor(focus);
            foreach (var (name, equipment) in equipmentOptions)
            {
                foreach (var days in DaySetsForEachCount())
                {
                    var plan = Generate(focus, days, equipment, ExerciseSeed.Library);

                    Assert.Equal(days.Length, plan.Days.Count);
                    foreach (var day in plan.Days.Where(d => d.Exercises.Count < perDay))
                    {
                        shortDays.Add($"{focus} {name} {day.Name} {day.Exercises.Count}/{perDay}");
                    }
                }
            }
        }

        Assert.Empty(shortDays);
    }

    // ---- Helpers ----

    private WorkoutPlan Generate(
        PlanFocus focus,
        IReadOnlyCollection<DayOfWeek> days,
        IReadOnlyCollection<Equipment> equipment,
        IEnumerable<Exercise> library)
    {
        var result = _generator.Generate(new PlanRequest(focus, days, equipment), library);
        Assert.True(result.Succeeded, string.Join(" ", result.Errors));
        return result.Plan!;
    }

    private static DayOfWeek[] FiveDays() =>
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];

    private static IEnumerable<DayOfWeek[]> DaySetsForEachCount() =>
    [
        [DayOfWeek.Tuesday, DayOfWeek.Saturday],
        MonWedFri,
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Friday],
        FiveDays(),
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday],
    ];

    /// <summary>Three approved strength exercises for every muscle and equipment pair.</summary>
    private static List<Exercise> BigLibrary()
    {
        var library = new List<Exercise>();
        foreach (var muscle in Enum.GetValues<MuscleGroup>())
        {
            foreach (var equipment in Enum.GetValues<Equipment>())
            {
                for (var n = 1; n <= 3; n++)
                {
                    library.Add(NewExercise($"{muscle} {equipment} {n}", muscle, equipment));
                }
            }
        }

        return library;
    }

    private static Exercise NewExercise(string name, MuscleGroup muscle, params Equipment[] needs) =>
        NewExercise(name, muscle, needs.Length == 0 ? Equipment.None : needs[0], needs: needs);

    private static Exercise NewExercise(
        string name,
        MuscleGroup muscle,
        Equipment equipment,
        ExerciseStatus status = ExerciseStatus.Approved,
        ExerciseKind kind = ExerciseKind.Strength,
        Equipment[]? needs = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            MuscleGroup = muscle,
            Equipment = [.. (needs ?? [equipment]).Where(e => e != Equipment.None).Select(e => new ExerciseEquipment { Equipment = e })],
            Status = status,
            Kind = kind,
        };

    private static Equipment[] Needs(Exercise exercise) => [.. exercise.Equipment.Select(e => e.Equipment).Order()];

    /// <summary>The plan as text, so two plans can be compared by value.</summary>
    private static string Describe(WorkoutPlan plan) =>
        string.Join(
            " | ",
            plan.Days.Select(d =>
                $"{d.DayOfWeek} {d.Name}: "
                + string.Join(", ", d.Exercises.Select(e => $"{e.Order}.{e.ExerciseId} {e.Sets}x{e.Reps}"))));
}
