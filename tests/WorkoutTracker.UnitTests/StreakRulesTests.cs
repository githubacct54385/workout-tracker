using WorkoutTracker.Api.Services;

namespace WorkoutTracker.UnitTests;

public class StreakRulesTests
{
    // A Friday; the plan trains Monday, Wednesday and Friday.
    private static readonly DateOnly Today = new(2026, 12, 4);

    [Theory]
    [InlineData("", 0)]
    [InlineData("12-04", 1)]
    // Today not logged yet doesn't break the run: Wednesday and Monday count.
    [InlineData("12-02,11-30", 2)]
    // Rest days between don't break it or count.
    [InlineData("12-04,12-02,11-30,11-27", 4)]
    // Wednesday was missed, so only today counts.
    [InlineData("12-04,11-30,11-27", 1)]
    // A set on a rest day counts.
    [InlineData("12-03,12-02", 2)]
    // Missed Wednesday, nothing since: no streak.
    [InlineData("11-30", 0)]
    public void CountsActiveDays_UntilAMissedTrainingDay(string dates, int expected)
    {
        var active = dates.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(d => DateOnly.ParseExact($"2026-{d}", "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture))
            .ToHashSet();

        var streak = StreakRules.Count(
            Today, active, d => d.DayOfWeek is DayOfWeek.Monday or DayOfWeek.Wednesday or DayOfWeek.Friday);

        Assert.Equal(expected, streak);
    }
}
