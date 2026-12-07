using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.UnitTests;

public class MuscleHeatTests
{
    [Fact]
    public void MainMuscleCountsOnePerSet_HelpersHalf_ShadedAgainstTheTop()
    {
        // Chest 6, shoulders 3 + 3 = 6, triceps 1.5 + 1.5 = 3, core 1.5.
        var levels = MuscleHeat.Levels(
        [
            Work(MuscleGroup.Chest, 6),
            Work(MuscleGroup.Shoulders, 3, MuscleGroup.Triceps, MuscleGroup.Core),
            Work(MuscleGroup.Shoulders, 3, MuscleGroup.Triceps),
        ]);

        Assert.Equal(HeatLevel.Main, levels[MuscleGroup.Chest]);
        Assert.Equal(HeatLevel.Main, levels[MuscleGroup.Shoulders]);
        Assert.Equal(HeatLevel.Moderate, levels[MuscleGroup.Triceps]);
        Assert.Equal(HeatLevel.Light, levels[MuscleGroup.Core]);
        Assert.False(levels.ContainsKey(MuscleGroup.Quads));
    }

    [Theory]
    [InlineData(4, HeatLevel.Main)]
    [InlineData(3, HeatLevel.Moderate)]
    [InlineData(2, HeatLevel.Moderate)]
    [InlineData(1, HeatLevel.Light)]
    public void TheShadesSplitAtAThirdAndTwoThirds(int sets, HeatLevel expected)
    {
        var levels = MuscleHeat.Levels([Work(MuscleGroup.Chest, 6), Work(MuscleGroup.Quads, sets)]);

        Assert.Equal(expected, levels[MuscleGroup.Quads]);
    }

    [Fact]
    public void NoSets_ColorsNothing()
    {
        Assert.Empty(MuscleHeat.Levels([Work(MuscleGroup.Chest, 0, MuscleGroup.Triceps)]));
    }

    [Fact]
    public void FullBody_ColorsEveryOtherMuscleLightly()
    {
        var levels = MuscleHeat.Levels([Work(MuscleGroup.FullBody, 3), Work(MuscleGroup.Chest, 3)]);

        Assert.Equal(HeatLevel.Main, levels[MuscleGroup.Chest]);
        Assert.Equal(HeatLevel.Light, levels[MuscleGroup.Calves]);
        Assert.Equal(Enum.GetValues<MuscleGroup>().Length - 1, levels.Count);
    }

    private static MuscleWork Work(MuscleGroup main, int sets, params MuscleGroup[] helpers) => new("Exercise", main, helpers, sets);
}
