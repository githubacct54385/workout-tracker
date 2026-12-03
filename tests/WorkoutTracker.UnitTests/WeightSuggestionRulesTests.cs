using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Models;
using WorkoutTracker.Shared.Units;

namespace WorkoutTracker.UnitTests;

/// <summary>The rules for suggesting a weight increase (#27).</summary>
public class WeightSuggestionRulesTests
{
    private static readonly Equipment[] Dumbbell = [Equipment.Dumbbell];
    private static readonly Equipment[] NoEquipment = [];

    // When to suggest

    [Fact]
    public void EveryRepAtTheTopOfTheRange_Suggests()
    {
        var suggestion = Suggest([Session(20m, 12, 12, 12, 12)]);

        Assert.NotNull(suggestion);
        Assert.Equal((20m, 12, 22.5m, 25m), (suggestion.LastWeightLb, suggestion.LastReps, suggestion.SmallStepLb, suggestion.BiggerStepLb));
        Assert.False(suggestion.IsQuiet);
    }

    [Theory]
    [InlineData(new[] { 12, 10, 9, 8 })]
    [InlineData(new[] { 12, 12, 12, 11 })]
    [InlineData(new[] { 10, 10, 10, 10 })] // Inside the 8–12 range, but not the top.
    [InlineData(new[] { 12, 12, 12 })] // One set short.
    public void MissedReps_DoesNotSuggest(int[] reps) =>
        Assert.Null(Suggest([Session(20m, reps)]));

    [Fact]
    public void MoreRepsThanTheTop_Suggests() =>
        Assert.NotNull(Suggest([Session(20m, 15, 14, 13, 12)]));

    [Theory]
    [InlineData(20, 20, true)] // Endurance 15–20: the top is 20.
    [InlineData(18, 20, false)]
    [InlineData(5, 5, true)] // Strength 5 × 5.
    [InlineData(4, 5, false)]
    public void TheTargetIsTheTopOfTheRange(int done, int targetReps, bool expected) =>
        Assert.Equal(expected, WeightSuggestionRules.HitEveryRep(Session(20m, done, done, done, done), plannedSets: 4, targetReps));

    [Fact]
    public void NothingLoggedBefore_DoesNotSuggest() =>
        Assert.Null(Suggest([]));

    [Fact]
    public void OnlyTheLastSessionDecides()
    {
        Assert.NotNull(Suggest([Session(20m, 12, 12, 12, 12), Session(20m, 12, 10, 9, 8)]));
        Assert.Null(Suggest([Session(20m, 12, 10, 9, 8), Session(20m, 12, 12, 12, 12)]));
    }

    [Fact]
    public void TheWeightIsTheLastSetsWeight()
    {
        var sets = Session(20m, 12, 12, 12, 12);
        sets[3].WeightLb = 25m;

        Assert.Equal(25m, Suggest([sets])!.LastWeightLb);
    }

    // Step sizes

    [Theory]
    [InlineData(new[] { Equipment.Dumbbell }, MuscleGroup.Chest, 2.5, 5)]
    [InlineData(new[] { Equipment.Kettlebell }, MuscleGroup.Glutes, 2.5, 5)]
    [InlineData(new[] { Equipment.Dumbbell, Equipment.Bench }, MuscleGroup.Chest, 2.5, 5)]
    [InlineData(new[] { Equipment.Barbell, Equipment.Bench }, MuscleGroup.Chest, 5, 10)]
    [InlineData(new[] { Equipment.Barbell }, MuscleGroup.Shoulders, 5, 10)]
    [InlineData(new[] { Equipment.Barbell, Equipment.SquatRack }, MuscleGroup.Quads, 10, 20)]
    [InlineData(new[] { Equipment.Barbell }, MuscleGroup.LowerBack, 10, 20)]
    [InlineData(new[] { Equipment.Barbell, Equipment.Bench }, MuscleGroup.Glutes, 10, 20)]
    [InlineData(new[] { Equipment.Barbell, Equipment.Dumbbell }, MuscleGroup.Chest, 5, 10)] // Barbell wins.
    [InlineData(new[] { Equipment.Machine }, MuscleGroup.Quads, 5, 10)]
    [InlineData(new[] { Equipment.Cable }, MuscleGroup.Triceps, 5, 10)]
    [InlineData(new[] { Equipment.ResistanceBand }, MuscleGroup.Shoulders, 5, 10)]
    public void StepSizes_InPounds(Equipment[] equipment, MuscleGroup mainMuscle, double small, double bigger) =>
        Assert.Equal(new StepSizes((decimal)small, (decimal)bigger), WeightSuggestionRules.WeightSteps(equipment, mainMuscle, WeightUnit.Lb));

    [Theory]
    [InlineData(new[] { Equipment.Dumbbell }, MuscleGroup.Chest, 1, 2.5)]
    [InlineData(new[] { Equipment.Barbell, Equipment.Bench }, MuscleGroup.Chest, 2.5, 5)]
    [InlineData(new[] { Equipment.Barbell, Equipment.SquatRack }, MuscleGroup.Quads, 5, 10)]
    [InlineData(new[] { Equipment.Machine }, MuscleGroup.Quads, 2.5, 5)]
    public void StepSizes_InKilograms(Equipment[] equipment, MuscleGroup mainMuscle, double small, double bigger) =>
        Assert.Equal(new StepSizes((decimal)small, (decimal)bigger), WeightSuggestionRules.WeightSteps(equipment, mainMuscle, WeightUnit.Kg));

    [Fact]
    public void Kilograms_TheButtonsShowRoundKgNumbers()
    {
        var tenKg = UnitConversion.ToStoredPounds(10m, WeightUnit.Kg);

        var suggestion = Suggest([Session(tenKg, 12, 12, 12, 12)], unit: WeightUnit.Kg)!;

        Assert.Equal(11m, UnitConversion.ToDisplayWeight(suggestion.SmallStepLb!.Value, WeightUnit.Kg));
        Assert.Equal(12.5m, UnitConversion.ToDisplayWeight(suggestion.BiggerStepLb!.Value, WeightUnit.Kg));
        Assert.Equal(UnitConversion.ToStoredPounds(11m, WeightUnit.Kg), suggestion.SmallStepLb);
    }

    [Theory]
    [InlineData(20.0, WeightUnit.Kg, 1.0, 10.0)] // 20 lb shows as 9.1 kg; 10.1 kg rounds to 10 kg.
    [InlineData(22.4, WeightUnit.Lb, 2.5, 25.0)] // 24.9 lb rounds to 25 lb.
    [InlineData(135.0, WeightUnit.Lb, 5.0, 140.0)]
    public void StepUp_RoundsToTheNearestHalfUnit(double lastLb, WeightUnit unit, double step, double expectedShown) =>
        Assert.Equal(
            (decimal)expectedShown,
            UnitConversion.ToDisplayWeight(WeightSuggestionRules.StepUpLb((decimal)lastLb, (decimal)step, unit)!.Value, unit));

    [Fact]
    public void StepUp_PastTheWeightLimit_IsLeftOut()
    {
        var suggestion = Suggest([Session(1996m, 12, 12, 12, 12)])!;

        Assert.Equal(1998.5m, suggestion.SmallStepLb);
        Assert.Null(suggestion.BiggerStepLb);
    }

    [Fact]
    public void Bodyweight_StepsAreOneAndTwoMoreRepsPerSet()
    {
        var suggestion = Suggest([Session(null, 12, 12, 12, 12)], NoEquipment)!;

        Assert.Equal((null, 12, 13, 14), (suggestion.LastWeightLb, suggestion.LastReps, suggestion.SmallStepReps, suggestion.BiggerStepReps));
        Assert.Null(suggestion.SmallStepLb);
        Assert.Null(suggestion.BiggerStepLb);
    }

    [Fact]
    public void Bodyweight_PullUpBarAddsNoWeight() =>
        Assert.Equal(13, Suggest([Session(null, 12, 12, 12, 12)], [Equipment.PullUpBar])!.SmallStepReps);

    // After "Stay"

    [Fact]
    public void Stay_AsksAgainNextTime()
    {
        var suggestion = Suggest([Session(20m, 12, 12, 12, 12), Session(20m, 12, 12, 12, 12)])!;

        Assert.Equal(1, suggestion.StaysInARow);
        Assert.False(suggestion.IsQuiet);
    }

    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(4, true)]
    public void ThreeStaysInARow_BecomeTheQuieterLine(int stays, bool quiet)
    {
        var sessions = Enumerable.Range(0, stays + 1).Select(_ => Session(20m, 12, 12, 12, 12)).ToList();

        var suggestion = Suggest(sessions)!;

        Assert.Equal(stays, suggestion.StaysInARow);
        Assert.Equal(quiet, suggestion.IsQuiet);
    }

    [Fact]
    public void GoingUp_EndsTheStays()
    {
        // Newest first: 25, 25, 20, 20. The last two are Stays; going from 20 to 25 was not.
        var suggestion = Suggest(
        [
            Session(25m, 12, 12, 12, 12),
            Session(25m, 12, 12, 12, 12),
            Session(20m, 12, 12, 12, 12),
            Session(20m, 12, 12, 12, 12),
        ])!;

        Assert.Equal(1, suggestion.StaysInARow);
    }

    [Fact]
    public void ASessionAfterMissedReps_IsNotAStay()
    {
        // Newest first. The session before the last missed reps, so no suggestion was made then.
        var suggestion = Suggest(
        [
            Session(20m, 12, 12, 12, 12),
            Session(20m, 12, 12, 12, 12),
            Session(20m, 12, 10, 9, 8),
            Session(20m, 12, 12, 12, 12),
        ])!;

        Assert.Equal(1, suggestion.StaysInARow);
    }

    [Fact]
    public void GoingDown_CountsAsAStay() =>
        Assert.Equal(1, Suggest([Session(15m, 12, 12, 12, 12), Session(20m, 12, 12, 12, 12)])!.StaysInARow);

    [Fact]
    public void Bodyweight_MoreRepsPerSetEndsTheStays()
    {
        var sessions = new List<List<SetLog>>
        {
            Session(null, 13, 13, 13, 13),
            Session(null, 12, 12, 12, 12),
            Session(null, 12, 12, 12, 12),
        };

        Assert.Equal(0, Suggest(sessions, NoEquipment)!.StaysInARow);
    }

    private static Shared.Dtos.WeightSuggestionDto? Suggest(
        IReadOnlyList<List<SetLog>> newestFirst, Equipment[]? equipment = null, WeightUnit unit = WeightUnit.Lb) =>
        WeightSuggestionRules.Suggest(
            [.. newestFirst],
            plannedSets: 4,
            targetReps: 12,
            equipment ?? Dumbbell,
            MuscleGroup.Chest,
            unit);

    private static List<SetLog> Session(decimal? weightLb, params int[] reps) =>
        [.. reps.Select((r, i) => new SetLog { Id = Guid.NewGuid(), SetNumber = i + 1, Reps = r, WeightLb = weightLb })];
}
