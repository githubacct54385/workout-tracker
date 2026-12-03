namespace WorkoutTracker.Shared.Models;

/// <summary>An exercise in the shared library.</summary>
public class Exercise
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    public string Description { get; set; } = string.Empty;

    public ExerciseKind Kind { get; set; }

    /// <summary>The main muscle group the exercise works.</summary>
    public MuscleGroup MuscleGroup { get; set; }

    /// <summary>Other muscle groups that help, for example triceps in a bench press.</summary>
    public List<ExerciseHelperMuscle> HelperMuscles { get; set; } = [];

    /// <summary>
    /// Every item the exercise needs, for example Dumbbell and Bench. Empty
    /// means bodyweight. A plan only uses it when the user has all of them.
    /// </summary>
    public List<ExerciseEquipment> Equipment { get; set; } = [];

    /// <summary>Only Approved exercises are used in plans and shown to everyone.</summary>
    public ExerciseStatus Status { get; set; } = ExerciseStatus.Pending;
}
