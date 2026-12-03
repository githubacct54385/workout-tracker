using WorkoutTracker.Api.Services.Planning;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.UnitTests;

/// <summary>The rough workout duration: sets × (rest by focus + 45 s), rounded up to 5 minutes.</summary>
public class WorkoutDurationTests
{
    [Theory]
    [InlineData(PlanFocus.Strength, 180)]
    [InlineData(PlanFocus.Muscle, 90)]
    [InlineData(PlanFocus.General, 60)]
    [InlineData(PlanFocus.Endurance, 45)]
    public void RestBetweenSets_DependsOnTheFocus(PlanFocus focus, int seconds) =>
        Assert.Equal(seconds, WorkoutDuration.RestSecondsFor(focus));

    [Theory]
    [InlineData(PlanFocus.Muscle, 20, 45)] // 20 × 135 s = 45 min exactly
    [InlineData(PlanFocus.Strength, 20, 75)] // 20 × 225 s = 75 min
    [InlineData(PlanFocus.General, 15, 30)] // 15 × 105 s = 26.25 min, rounded up to 30
    [InlineData(PlanFocus.Endurance, 18, 30)] // 18 × 90 s = 27 min, rounded up to 30
    [InlineData(PlanFocus.Muscle, 1, 5)] // 2.25 min, rounded up to 5
    [InlineData(PlanFocus.Muscle, 0, 0)]
    public void Estimate_IsSetsTimesRestPlusWork_RoundedUpToFiveMinutes(PlanFocus focus, int sets, int minutes) =>
        Assert.Equal(minutes, WorkoutDuration.EstimateMinutes(focus, sets));

    [Fact]
    public void Estimate_RejectsNegativeSets() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => WorkoutDuration.EstimateMinutes(PlanFocus.Muscle, -1));
}
