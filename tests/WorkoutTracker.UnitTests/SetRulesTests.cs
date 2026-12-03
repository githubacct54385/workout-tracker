using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.UnitTests;

/// <summary>The rules for a logged set (#20): what one click logs, when a set is adjusted, and the limits.</summary>
public class SetRulesTests
{
    [Theory]
    [InlineData(PlanFocus.Muscle, 8, 12)]
    [InlineData(PlanFocus.Strength, 5, 5)]
    [InlineData(PlanFocus.Endurance, 15, 20)]
    [InlineData(PlanFocus.General, 10, 10)]
    [InlineData(PlanFocus.General, 14, 14)]
    public void PrescribedReps_IsTheTopOfTheRange(PlanFocus focus, int plannedReps, int expected) =>
        Assert.Equal(expected, SetRules.PrescribedReps(focus, plannedReps));

    [Theory]
    [InlineData(12, 50.0, 12, 50.0, false)]
    [InlineData(11, 50.0, 12, 50.0, true)]
    [InlineData(13, 50.0, 12, 50.0, true)]
    [InlineData(12, 52.5, 12, 50.0, true)]
    [InlineData(12, 47.5, 12, 50.0, true)]
    [InlineData(12, 20.0, 12, null, false)]
    [InlineData(10, 20.0, 12, null, true)]
    [InlineData(12, null, 12, null, false)]
    [InlineData(12, null, 12, 50.0, true)]
    public void IsAdjusted_WhenRepsOrWeightDifferFromThePlan(
        int reps, double? weightLb, int prescribedReps, double? plannedWeightLb, bool expected) =>
        Assert.Equal(
            expected,
            SetRules.IsAdjusted(reps, (decimal?)weightLb, prescribedReps, (decimal?)plannedWeightLb));

    [Fact]
    public void IsAdjusted_ComparesExactPounds()
    {
        var tenKg = 10m / 0.45359237m;

        Assert.False(SetRules.IsAdjusted(12, tenKg, 12, tenKg));
        Assert.True(SetRules.IsAdjusted(12, 22m, 12, tenKg));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(true, Equipment.None)]
    [InlineData(true, Equipment.PullUpBar)]
    [InlineData(true, Equipment.Bench)]
    [InlineData(true, Equipment.SquatRack, Equipment.Bench)]
    [InlineData(false, Equipment.Dumbbell)]
    [InlineData(false, Equipment.Dumbbell, Equipment.Bench)]
    [InlineData(false, Equipment.Barbell, Equipment.SquatRack)]
    public void IsBodyweight_WhenTheExerciseLiftsNoWeight(bool expected, params Equipment[] needs)
    {
        var exercise = new Exercise
        {
            Name = "Test",
            Equipment = [.. needs.Select(e => new ExerciseEquipment { Equipment = e })],
        };

        Assert.Equal(expected, SetRules.IsBodyweight(exercise));
    }

    [Theory]
    [InlineData(12, 20.0, false, null)]
    [InlineData(1, 0.5, false, null)]
    [InlineData(1000, 2000.0, false, null)]
    [InlineData(12, null, true, null)]
    [InlineData(0, 20.0, false, "Reps must be between 1 and 1000.")]
    [InlineData(1001, 20.0, false, "Reps must be between 1 and 1000.")]
    [InlineData(12, null, false, "Enter a weight for this exercise.")]
    [InlineData(12, 0.0, false, "The weight must be more than 0 and at most 2000 lb.")]
    [InlineData(12, 2000.5, false, "The weight must be more than 0 and at most 2000 lb.")]
    [InlineData(12, 20.0, true, "Exercises that lift only your body weight don't take a weight.")]
    public void Validate_AcceptsOnlySensibleRepsAndWeights(int reps, double? weightLb, bool isBodyweight, string? error) =>
        Assert.Equal(error, SetRules.Validate(reps, (decimal?)weightLb, isBodyweight));
}
