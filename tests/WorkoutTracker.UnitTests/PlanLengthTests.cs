using WorkoutTracker.Api.Data.Seed;
using WorkoutTracker.Api.Services.Planning;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.UnitTests;

public class PlanLengthTests
{
    private static readonly Equipment[] FullGym =
        [.. Enum.GetValues<Equipment>().Where(e => e != Equipment.None)];

    private readonly PlanGenerator _generator = new();

    public static TheoryData<PlanFocus, int> EveryChoice()
    {
        var data = new TheoryData<PlanFocus, int>();
        foreach (var focus in Enum.GetValues<PlanFocus>())
        {
            foreach (var minutes in WorkoutLengths.Minutes)
            {
                data.Add(focus, minutes);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(EveryChoice))]
    public void EveryDay_FitsTheTimeWithinSensibleLimits(PlanFocus focus, int minutes)
    {
        // The most work a day may hold: past this, a long choice comes out shorter.
        var longest = WorkoutDuration.EstimateMinutes(focus, PlanRules.MaxExercisesPerDay * PlanRules.MaxSetsFor(focus));
        var expected = Math.Min(minutes, longest);

        for (var days = PlanRules.MinTrainingDays; days <= PlanRules.MaxTrainingDays; days++)
        {
            foreach (var day in Generate(focus, minutes, days, FullGym).Days)
            {
                var estimate = WorkoutDuration.EstimateMinutes(focus, day.Exercises.Sum(e => e.Sets));
                Assert.InRange(estimate, expected - 5, expected);
                Assert.InRange(day.Exercises.Count, 1, PlanRules.MaxExercisesPerDay);
                Assert.All(day.Exercises, e =>
                    Assert.InRange(e.Sets, PlanRules.MinSetsPerExercise, PlanRules.MaxSetsFor(focus)));
            }
        }
    }

    [Theory]
    [InlineData(PlanFocus.Strength)]
    [InlineData(PlanFocus.Muscle)]
    [InlineData(PlanFocus.Endurance)]
    [InlineData(PlanFocus.General)]
    public void FifteenMinutes_IsMadeOfCompoundLifts(PlanFocus focus)
    {
        var byId = ExerciseSeed.Library.ToDictionary(e => e.Id);

        for (var seed = 0; seed < 10; seed++)
        {
            var plan = Generate(focus, 15, 3, FullGym, seed);

            Assert.All(plan.Days.SelectMany(d => d.Exercises), e =>
                Assert.True(PlanRules.IsCompound(byId[e.ExerciseId]), byId[e.ExerciseId].Name));
        }
    }

    [Fact]
    public void ShortDay_CutsSetsBeforeDroppingExercises()
    {
        // Strength's standard day is 4 exercises of 5 sets; 30 minutes holds 8 sets.
        var plan = Generate(PlanFocus.Strength, 30, 3, FullGym);

        Assert.All(plan.Days, d =>
        {
            Assert.Equal(4, d.Exercises.Count);
            Assert.All(d.Exercises, e => Assert.Equal(2, e.Sets));
        });
    }

    [Fact]
    public void SpareSets_GoToCompoundLiftsFirst()
    {
        var curl = ExerciseSeed.Library.Single(e => e.Name == "Dumbbell biceps curl");
        var press = ExerciseSeed.Library.Single(e => e.Name == "Barbell bench press");

        // 45 minutes of Strength is 12 sets: 2 each over five exercises, and 2 spare.
        var shared = PlanRules.SetsForDay(PlanFocus.Strength, 45, [curl, press, curl, curl, curl]);
        Assert.Equal([3, 3, 2, 2, 2], shared);
    }

    [Fact]
    public void LongerChoice_AddsAccessoryWork()
    {
        var shorter = Generate(PlanFocus.Muscle, 45, 3, FullGym);
        var longer = Generate(PlanFocus.Muscle, 90, 3, FullGym);

        Assert.All(shorter.Days, d => Assert.Equal(5, d.Exercises.Count));
        Assert.All(longer.Days, d => Assert.Equal(8, d.Exercises.Count));
    }

    [Theory]
    [MemberData(nameof(EveryChoice))]
    public void BodyweightOnly_StillMakesAPlanThatDoesNotRunOver(PlanFocus focus, int minutes)
    {
        var plan = Generate(focus, minutes, 5, []);

        Assert.All(plan.Days, d =>
            Assert.True(WorkoutDuration.EstimateMinutes(focus, d.Exercises.Sum(e => e.Sets)) <= minutes));
    }

    [Fact]
    public void LengthThatIsNotAChoice_IsRejected()
    {
        var result = _generator.Generate(
            new PlanRequest(PlanFocus.General, [DayOfWeek.Monday, DayOfWeek.Friday], [], Minutes: 50),
            ExerciseSeed.Library);

        Assert.Equal(["Pick how long each workout can be: 15, 30, 45, 60, 90, 120 minutes."], result.Errors);
    }

    private WorkoutPlan Generate(PlanFocus focus, int minutes, int days, Equipment[] equipment, int seed = 0)
    {
        var weekdays = Enumerable.Range(1, days).Select(i => (DayOfWeek)i).ToList();
        var result = _generator.Generate(
            new PlanRequest(focus, weekdays, equipment, seed, minutes), ExerciseSeed.Library);

        Assert.Empty(result.Errors);
        return result.Plan!;
    }
}
