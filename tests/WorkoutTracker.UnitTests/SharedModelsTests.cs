using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.UnitTests;

public class SharedModelsTests
{
    [Fact]
    public void SharedAssembly_DoesNotReferenceApiOrFrontEnd()
    {
        var references = typeof(Exercise).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name);

        Assert.DoesNotContain("WorkoutTracker.Api", references);
        Assert.DoesNotContain("WorkoutTracker.Web", references);
    }

    [Fact]
    public void NewExercise_IsPendingUntilReviewed()
    {
        var exercise = new Exercise { Name = "Push-up" };

        Assert.Equal(ExerciseStatus.Pending, exercise.Status);
    }

    [Fact]
    public void NewUserSettings_DefaultToPoundsAndMiles()
    {
        var settings = new UserSettings();

        Assert.Equal(WeightUnit.Lb, settings.WeightUnit);
        Assert.Equal(DistanceUnit.Miles, settings.DistanceUnit);
    }
}
