using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;
using WorkoutTracker.Shared.Units;

namespace WorkoutTracker.UnitTests;

/// <summary>
/// The Today page rules from #49: when an exercise and the day are done, the
/// finish-screen stats, the week strip, the plan calendar and the first-time
/// quick picks.
/// </summary>
public class WorkoutProgressRulesTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 3, 18, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0, 3, false)]
    [InlineData(2, 3, false)]
    [InlineData(3, 3, true)]
    [InlineData(5, 3, true)] // extra sets still count as done
    [InlineData(0, 0, false)] // nothing planned is never "done"
    public void AnExercise_IsDone_WhenItsLoggedSetsReachTheTarget(int logged, int planned, bool done) =>
        Assert.Equal(done, WorkoutProgressRules.IsExerciseDone(logged, planned));

    [Fact]
    public void TheDay_IsComplete_OnlyWhenEveryPlannedSetIsLogged()
    {
        Assert.True(WorkoutProgressRules.IsDayComplete([(3, 3), (4, 3), (3, 3)]));
        Assert.False(WorkoutProgressRules.IsDayComplete([(3, 3), (2, 3), (5, 3)]));
        Assert.False(WorkoutProgressRules.IsDayComplete([]));
    }

    [Fact]
    public void TotalWeight_IsRepsTimesWeight_AndBodyweightSetsCountZero()
    {
        SetLog[] sets = [Set(10, 25m), Set(10, 25m), Set(8, 30m), Set(15, null)];

        Assert.Equal(740m, WorkoutProgressRules.TotalWeightLb(sets));
    }

    [Fact]
    public void Minutes_RunFromTheFirstSetToTheLast_Rounded()
    {
        SetLog[] sets = [Set(10, 20m, 0), Set(10, 20m, 31.6), Set(10, 20m, 12)];

        Assert.Equal(32, WorkoutProgressRules.Minutes(sets));
        Assert.Equal(0, WorkoutProgressRules.Minutes([Set(10, 20m, 5)]));
        Assert.Equal(0, WorkoutProgressRules.Minutes([]));
    }

    [Fact]
    public void PersonalBests_AreExercisesWhereTodaysHeaviestBeatsEveryEarlierWorkout()
    {
        var row = Guid.NewGuid();
        var press = Guid.NewGuid();
        var curl = Guid.NewGuid();
        var pushUp = Guid.NewGuid();
        SetLog[] today =
        [
            Set(10, 25m, exerciseId: row), Set(10, 30m, exerciseId: row), // 30 beats 25: a best
            Set(10, 20m, exerciseId: press), // 20 ties 20: not a best
            Set(10, 15m, exerciseId: curl), // never done with a weight before: nothing to beat
            Set(12, null, exerciseId: pushUp),
        ];
        var before = new Dictionary<Guid, decimal> { [row] = 25m, [press] = 20m };
        var names = new Dictionary<Guid, string> { [row] = "Dumbbell bent-over row", [press] = "Dumbbell press" };

        var bests = WorkoutProgressRules.PersonalBests(today, before, names);

        Assert.Equal([new PersonalBestDto(row, "Dumbbell bent-over row", 30m, 25m)], bests);
    }

    [Theory]
    [InlineData(-3, true, true, WeekDayStatus.Done)]
    [InlineData(-3, true, false, WeekDayStatus.Missed)]
    [InlineData(-2, false, false, WeekDayStatus.Rest)]
    [InlineData(0, true, false, WeekDayStatus.Today)]
    [InlineData(0, false, false, WeekDayStatus.Today)]
    [InlineData(1, true, false, WeekDayStatus.Upcoming)]
    [InlineData(2, false, false, WeekDayStatus.Rest)]
    public void WeekStrip_MarksEachDay(int offset, bool training, bool hasSets, WeekDayStatus status)
    {
        var today = new DateOnly(2026, 12, 3);

        Assert.Equal(status, WorkoutProgressRules.WeekStatus(today.AddDays(offset), today, training, hasSets));
    }

    [Theory]
    [InlineData("2026-11-30", "2026-11-30")] // Monday
    [InlineData("2026-12-03", "2026-11-30")] // Thursday
    [InlineData("2026-12-06", "2026-11-30")] // Sunday
    public void TheWeek_StartsOnMonday(string date, string monday) =>
        Assert.Equal(DateOnly.Parse(monday, System.Globalization.CultureInfo.InvariantCulture), WorkoutProgressRules.WeekStart(DateOnly.Parse(date, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void UpNext_IsTheNextTrainingDay_FollowingAPlanThatStartsLater()
    {
        var thursday = new DateOnly(2026, 12, 3);
        var current = Plan(new DateOnly(2026, 11, 1), endedOn: thursday, (DayOfWeek.Thursday, "Full body"), (DayOfWeek.Saturday, "Old day"));
        var next = Plan(thursday.AddDays(1), endedOn: null, (DayOfWeek.Monday, "Upper body"), (DayOfWeek.Sunday, "Lower body"));

        var found = PlanCalendar.NextTrainingDay([current, next], thursday, 7);

        // Saturday belongs to the new plan (no training), so Sunday is next.
        Assert.Equal(new DateOnly(2026, 12, 6), found!.Date);
        Assert.Equal("Lower body", found.Day.Name);
        Assert.Equal("Full body", PlanCalendar.TrainingDayOn([current, next], thursday)!.Day.Name);
        Assert.Null(PlanCalendar.NextTrainingDay([current], thursday, 7));
    }

    [Theory]
    [InlineData(WeightUnit.Lb, new[] { Equipment.Dumbbell }, new[] { 10.0, 15, 20, 25 })]
    [InlineData(WeightUnit.Kg, new[] { Equipment.Dumbbell, Equipment.Bench }, new[] { 5.0, 7.5, 10, 12.5 })]
    [InlineData(WeightUnit.Lb, new[] { Equipment.Barbell, Equipment.Bench }, new[] { 45.0, 65, 95, 135 })]
    [InlineData(WeightUnit.Kg, new[] { Equipment.Barbell }, new[] { 20.0, 30, 40, 60 })]
    [InlineData(WeightUnit.Lb, new[] { Equipment.Kettlebell }, new[] { 10.0, 20, 30, 40 })]
    [InlineData(WeightUnit.Kg, new[] { Equipment.Cable }, new[] { 5.0, 10, 15, 20 })]
    [InlineData(WeightUnit.Lb, new[] { Equipment.PullUpBar }, new double[0])]
    [InlineData(WeightUnit.Lb, new Equipment[0], new double[0])]
    public void FirstTimeQuickPicks_DependOnTheEquipmentAndUnit(WeightUnit unit, Equipment[] equipment, double[] expected) =>
        Assert.Equal(expected.Select(e => (decimal)e), StartingWeights.QuickPicks(equipment, unit));

    private static SetLog Set(int reps, decimal? weightLb, double minutes = 0, Guid? exerciseId = null) => new()
    {
        Id = Guid.NewGuid(),
        ExerciseId = exerciseId ?? Guid.Empty,
        Reps = reps,
        WeightLb = weightLb,
        CompletedAt = Start.AddMinutes(minutes),
    };

    private static WorkoutPlan Plan(DateOnly startsOn, DateOnly? endedOn, params (DayOfWeek Day, string Name)[] days) => new()
    {
        Id = Guid.NewGuid(),
        StartsOn = startsOn,
        EndedOn = endedOn,
        Days =
        [
            .. days.Select(d => new PlanDay
            {
                DayOfWeek = d.Day,
                Name = d.Name,
                Exercises = [new PlannedExercise { Id = Guid.NewGuid(), Sets = 3, Reps = 10 }],
            }),
        ],
    };
}
