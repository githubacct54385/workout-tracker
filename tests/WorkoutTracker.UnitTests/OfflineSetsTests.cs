using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;
using WorkoutTracker.Shared.Sync;

namespace WorkoutTracker.UnitTests;

public class OfflineSetsTests
{
    private static readonly DateOnly Day = new(2026, 12, 7);
    private static readonly DateTimeOffset Noon = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    public void TheNewestSaveWins(int minutesLater, bool wins)
    {
        Assert.Equal(wins, OfflineSets.Wins(Noon.AddMinutes(minutesLater), Noon));
    }

    [Fact]
    public void ChangingAWaitingSet_KeepsOneEntry_WithItsExerciseAndTime()
    {
        var logged = Save(Guid.NewGuid(), Guid.NewGuid(), 10);
        var edit = logged with { PlannedExerciseId = Guid.Empty, Reps = 8, CompletedAt = Noon.AddMinutes(5), UpdatedAt = Noon.AddMinutes(5) };

        var queued = Assert.Single(OfflineSets.Enqueue([logged], edit));

        Assert.Equal((logged.PlannedExerciseId, 8, Noon), (queued.PlannedExerciseId, queued.Reps, queued.CompletedAt));
    }

    [Fact]
    public void TodayShowsWaitingSets_AndDeletesAndEditsOfThem()
    {
        var planned = Guid.NewGuid();
        var kept = new LoggedSetDto(Guid.NewGuid(), 1, 10, 20);
        var removed = new LoggedSetDto(Guid.NewGuid(), 2, 10, 20);
        var exercise = new TodayExerciseDto(
            planned, Guid.NewGuid(), "Press", [], MuscleGroup.Chest, [], 1, 2, 8, 12, null, null, [kept, removed], null, false, true);
        var today = new TodayDto(Day, false, "Push", null, 1, 2, 2, 20, [exercise], null, true, [], null, null, []);
        var added = Save(Guid.NewGuid(), planned, 9);

        var shown = OfflineSets.Apply(
            today,
            [Save(kept.Id, Guid.Empty, 7), Save(removed.Id, Guid.Empty, 0) with { DeletedAt = Noon }, added]);

        var sets = shown.Exercises[0].LoggedSets;
        Assert.Equal([(kept.Id, 7), (added.Id, 9)], sets.Select(s => (s.Id, s.Reps)));
        Assert.True(shown.IsComplete);
        Assert.Equal(2, shown.SetsDone);
    }

    private static SyncSetDto Save(Guid id, Guid planned, int reps) => new(id, Day, planned, reps, 20, Noon, Noon, null);
}
