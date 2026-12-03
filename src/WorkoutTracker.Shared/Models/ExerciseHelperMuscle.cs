namespace WorkoutTracker.Shared.Models;

/// <summary>A muscle group that helps in an exercise, besides its main muscle group.</summary>
public class ExerciseHelperMuscle
{
    public Guid ExerciseId { get; set; }

    public MuscleGroup MuscleGroup { get; set; }
}
