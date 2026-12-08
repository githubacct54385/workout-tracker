using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;
using WorkoutTracker.Shared.Sync;

namespace WorkoutTracker.UnitTests;

public class OfflineSwapsTests
{
    private static readonly DateOnly Day = new(2026, 12, 8);
    private static readonly Guid Slot = Guid.NewGuid();
    private static readonly Guid Planned = Guid.NewGuid();
    private static readonly Guid Other = Guid.NewGuid();

    [Fact]
    public void ASwap_ShowsTheNewExercise_AndKeepsTheSetsAlreadyDone()
    {
        var today = Today(new LoggedSetDto(Guid.NewGuid(), 1, 10, 20));

        var exercise = OfflineSwaps.Apply(today, [new PendingSwap(Day, Slot, Other)]).Exercises.Single();

        Assert.Equal("Other", exercise.Name);
        Assert.Equal(30, exercise.WeightLb);
        Assert.Equal((2, 1, "Planned"), (exercise.Sets, exercise.EarlierSets, exercise.EarlierName));
        Assert.Empty(exercise.LoggedSets);
        var back = Assert.Single(exercise.Swaps!);
        Assert.Equal((Planned, true), (back.ExerciseId, back.IsPlanned));
    }

    [Fact]
    public void ASwapFromAnotherDay_ChangesNothing()
    {
        var today = Today();

        Assert.Equal(today, OfflineSwaps.Apply(today, [new PendingSwap(Day.AddDays(-1), Slot, Other)]));
    }

    [Fact]
    public void AQueuedSetDoneBeforeTheSwap_IsNotCountedAsTheNewExercise()
    {
        var now = DateTimeOffset.UtcNow;
        var swapped = OfflineSwaps.Apply(Today(), [new PendingSwap(Day, Slot, Other)]);

        var exercise = OfflineSets.Apply(
            swapped, [new SyncSetDto(Guid.NewGuid(), Day, Slot, 10, 20, now, now, null, Planned)]).Exercises.Single();

        Assert.Empty(exercise.LoggedSets);
        Assert.Equal((2, 1), (exercise.Sets, exercise.EarlierSets));
    }

    private static TodayDto Today(params LoggedSetDto[] logged) =>
        new(
            Day, false, "Full body", null, 1, 3, logged.Length, 15,
            [
                new TodayExerciseDto(
                    Slot, Planned, "Planned", [Equipment.Dumbbell], MuscleGroup.Chest, [], 1, 3, 8, 12, 20, null,
                    logged, null, false, false, Swaps: [new SwapOptionDto(Other, "Other", [], false, [], 30)]),
            ],
            null, false, [], null, null, []);
}
