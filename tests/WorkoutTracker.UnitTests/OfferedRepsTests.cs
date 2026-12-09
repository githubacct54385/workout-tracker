using System.Globalization;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Sets;

namespace WorkoutTracker.UnitTests;

public class OfferedRepsTests
{
    [Theory]
    // No earlier set: the plan's reps, then whatever was just logged, lower or higher.
    [InlineData("", "", 12)]
    [InlineData("10", "", 10)]
    [InlineData("14", "", 14)]
    // Last time is followed set by set while today matches it.
    [InlineData("", "12 12 9", 12)]
    [InlineData("12", "12 12 9", 12)]
    [InlineData("12 12", "12 12 9", 9)]
    // A different number logged today is kept.
    [InlineData("10", "12 12 9", 10)]
    [InlineData("10 10", "12 12 9", 10)]
    // Past last time's set count, the last one logged is kept.
    [InlineData("12 12 9", "12 12 9", 9)]
    public void TheRepsOfferedAreTheUsersOwn(string today, string lastTime, int offered)
    {
        Assert.Equal(offered, OfferedReps.For(Sets(today, 20), Sets(lastTime, 20), 12, 20));
    }

    [Fact]
    public void GoingUpInWeight_GoesBackToThePlansReps()
    {
        var lastTime = Sets("9 9 9", 20);

        Assert.Equal(12, OfferedReps.For([], lastTime, 12, 25, pickedWeightLb: 25));
        Assert.Equal(9, OfferedReps.For([], lastTime, 12, 20, pickedWeightLb: 20));
        // Once a heavier set is logged, its reps are kept, also after a reload.
        Assert.Equal(11, OfferedReps.For(Sets("11", 25), lastTime, 12, 25));
        Assert.Equal(9, OfferedReps.For(Sets("9", 25), Sets("9 8", 20), 12, 25));
    }

    [Fact]
    public void Bodyweight_FollowsTheSameRules_AndKeepsRepsPickedOnTheSuggestion()
    {
        var lastTime = Sets("12 13 12", null);

        Assert.Equal(13, OfferedReps.For(Sets("12", null), lastTime, 12));
        Assert.Equal(14, OfferedReps.For([], lastTime, 12, pickedReps: 14));
        Assert.Equal(12, OfferedReps.For(Sets("12", null), lastTime, 12, pickedReps: 12));
    }

    private static List<LoggedSetDto> Sets(string reps, int? weightLb) =>
        [.. reps.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select((r, i) => new LoggedSetDto(Guid.NewGuid(), i + 1, int.Parse(r, CultureInfo.InvariantCulture), weightLb))];
}
