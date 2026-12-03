using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;
using WorkoutTracker.Shared.Units;

namespace WorkoutTracker.UnitTests;

/// <summary>The limits for a weight typed with "Other…" on a weight suggestion (#27).</summary>
public class WeightLimitsTests
{
    [Theory]
    [InlineData(0.5, WeightUnit.Lb)]
    [InlineData(27.5, WeightUnit.Lb)]
    [InlineData(2000, WeightUnit.Lb)]
    [InlineData(0.1, WeightUnit.Kg)]
    [InlineData(13, WeightUnit.Kg)]
    [InlineData(907.1, WeightUnit.Kg)]
    public void AnyWeightAbove0UpToTheLimit_IsAccepted(double shown, WeightUnit unit) =>
        Assert.Null(WeightLimits.Validate((decimal)shown, unit));

    [Theory]
    [InlineData(0, WeightUnit.Lb)]
    [InlineData(-5, WeightUnit.Lb)]
    [InlineData(2000.1, WeightUnit.Lb)]
    [InlineData(0, WeightUnit.Kg)]
    [InlineData(-1, WeightUnit.Kg)]
    [InlineData(907.2, WeightUnit.Kg)] // 2,000.04 lb.
    [InlineData(900000, WeightUnit.Kg)]
    public void ZeroNegativeAndOverTheLimit_AreRejected(double shown, WeightUnit unit) =>
        Assert.NotNull(WeightLimits.Validate((decimal)shown, unit));

    [Fact]
    public void TheLimitIsTheSetLimitInBothUnits()
    {
        Assert.Equal(SetLimits.MaxWeightLb, WeightLimits.MaxShown(WeightUnit.Lb));
        Assert.Equal(907.1m, WeightLimits.MaxShown(WeightUnit.Kg));
        Assert.True(UnitConversion.ToStoredPounds(907.1m, WeightUnit.Kg) <= SetLimits.MaxWeightLb);
        Assert.Equal("Enter a weight more than 0 and at most 907.1 kg.", WeightLimits.Validate(0, WeightUnit.Kg));
        Assert.Equal("Enter a weight more than 0 and at most 2,000 lb.", WeightLimits.Validate(0, WeightUnit.Lb));
    }

    [Fact]
    public void TheWeightIsStoredAsExactPounds() =>
        Assert.Equal(13m / UnitConversion.KilogramsPerPound, UnitConversion.ToStoredPounds(13m, WeightUnit.Kg));

    [Theory]
    [InlineData(1, true)]
    [InlineData(14, true)]
    [InlineData(SetLimits.MaxReps, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(SetLimits.MaxReps + 1, false)]
    public void BodyweightReps_AreBetween1AndTheLimit(int reps, bool accepted) =>
        Assert.Equal(accepted, WeightLimits.ValidateReps(reps) is null);
}
