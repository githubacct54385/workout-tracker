using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.IntegrationTests.Journeys;

/// <summary>
/// The API journey from #31, "a user's first two weeks", run once for a user
/// who starts in lb and once for a user who starts in kg.
/// </summary>
/// <remarks>
/// <para>How it is built:</para>
/// <list type="bullet">
/// <item><see cref="FirstTwoWeeksJourney"/> holds the 16 steps, one method each,
/// and <see cref="JourneyDriver"/> makes the HTTP calls for one user.</item>
/// <item>There is one test per step. A test replays the journey from step 1 up
/// to its step with <see cref="FirstTwoWeeksJourney.RunThroughAsync"/>, so a
/// failure names the first step that broke.</item>
/// <item>Steps that need a feature that is not built yet are skipped with the
/// issue number, from <see cref="JourneyFeatures"/>. The PR for #18, #19, #20
/// or #27 sets its constant there to null: that un-skips its tests here and
/// adds its steps to every replay.</item>
/// <item>The journey moves the app's fake clock (<see cref="TestAppFactory.Clock"/>)
/// as it goes from day to day. That clock can only move forward, so each journey
/// starts on the next Monday after the clock's date, and a step that looks back
/// at an earlier day leaves the clock where it is.</item>
/// </list>
/// <para>
/// Tests in one class run one at a time, so the shared app (and later its
/// clock) is never moved by two journeys at once. Each journey has its own user.
/// </para>
/// </remarks>
public class FirstTwoWeeksJourneyTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    public static TheoryData<WeightUnit> StartUnits => new() { WeightUnit.Lb, WeightUnit.Kg };

    private FirstTwoWeeksJourney Journey(WeightUnit startUnit) => new(factory, startUnit, MoveClockForward);

    /// <summary>Moves the app's clock to a later moment; an earlier one leaves it where it is.</summary>
    private void MoveClockForward(DateTimeOffset moment)
    {
        if (moment > factory.Clock.GetUtcNow())
        {
            factory.Clock.SetUtcNow(moment);
        }
    }

    // Week 1

    [Theory]
    [MemberData(nameof(StartUnits))]
    public Task Step01_SignUpAndSetWeightUnit(WeightUnit startUnit) => Journey(startUnit).RunThroughAsync(1);

    [Theory]
    [MemberData(nameof(StartUnits))]
    public Task Step02_OnMonday_CreatePlan_StartsToday(WeightUnit startUnit) => Journey(startUnit).RunThroughAsync(2);

    [Theory(Skip = JourneyFeatures.Today)]
    [MemberData(nameof(StartUnits))]
    public Task Step03_TodayIsFullBody_FiveExercisesAtFourByEightToTwelve(WeightUnit startUnit) => Journey(startUnit).RunThroughAsync(3);

    [Theory(Skip = JourneyFeatures.SetLogging)]
    [MemberData(nameof(StartUnits))]
    public Task Step04_EnterStartingWeights_LogEverySetWithOneClick(WeightUnit startUnit) => Journey(startUnit).RunThroughAsync(4);

    [Theory(Skip = JourneyFeatures.SetLogging)]
    [MemberData(nameof(StartUnits))]
    public Task Step05_DayShowsTwentyOfTwentySetsDone(WeightUnit startUnit) => Journey(startUnit).RunThroughAsync(5);

    [Theory(Skip = JourneyFeatures.Today)]
    [MemberData(nameof(StartUnits))]
    public Task Step06_TuesdayIsARestDay(WeightUnit startUnit) => Journey(startUnit).RunThroughAsync(6);

    [Theory(Skip = JourneyFeatures.SetLogging)]
    [MemberData(nameof(StartUnits))]
    public Task Step07_WednesdayAndFriday_OneExerciseMissesReps(WeightUnit startUnit) => Journey(startUnit).RunThroughAsync(7);

    [Theory]
    [MemberData(nameof(StartUnits))]
    public Task Step08_LogOut(WeightUnit startUnit) => Journey(startUnit).RunThroughAsync(8);

    // Week 2

    [Theory]
    [MemberData(nameof(StartUnits))]
    public Task Step09_LogBackIn_PlanSetsAndUnitAreStillThere(WeightUnit startUnit) => Journey(startUnit).RunThroughAsync(9);

    [Theory(Skip = JourneyFeatures.WeightSuggestions)]
    [MemberData(nameof(StartUnits))]
    public Task Step10_WeightSuggestions_BiggerStepStayAndOther(WeightUnit startUnit) => Journey(startUnit).RunThroughAsync(10);

    [Theory(Skip = JourneyFeatures.WeightSuggestions)]
    [MemberData(nameof(StartUnits))]
    public Task Step11_LogMondayAtTheNewWeights(WeightUnit startUnit) => Journey(startUnit).RunThroughAsync(11);

    [Theory]
    [MemberData(nameof(StartUnits))]
    public Task Step12_SwitchUnitsAndBack_NoDrift(WeightUnit startUnit) => Journey(startUnit).RunThroughAsync(12);

    [Theory(Skip = JourneyFeatures.SetLogging)]
    [MemberData(nameof(StartUnits))]
    public Task Step13_LogWednesday(WeightUnit startUnit) => Journey(startUnit).RunThroughAsync(13);

    [Theory(Skip = JourneyFeatures.SetLogging)]
    [MemberData(nameof(StartUnits))]
    public Task Step14_RegenerateAfterWednesdaysWorkout_StartsTomorrow(WeightUnit startUnit) => Journey(startUnit).RunThroughAsync(14);

    [Theory]
    [MemberData(nameof(StartUnits))]
    public Task Step15_RegenerateWithNothingLoggedToday_StartsToday(WeightUnit startUnit) => Journey(startUnit).RunThroughAsync(15);

    [Theory]
    [MemberData(nameof(StartUnits))]
    public Task Step16_ASecondUserSeesAndChangesNoneOfIt(WeightUnit startUnit) => Journey(startUnit).RunThroughAsync(16);
}
