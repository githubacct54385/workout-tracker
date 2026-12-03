namespace WorkoutTracker.Shared.Models;

/// <summary>An exercise in the shared library.</summary>
public class Exercise
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    public string Description { get; set; } = string.Empty;

    public ExerciseKind Kind { get; set; }

    public MuscleGroup MuscleGroup { get; set; }

    public Equipment Equipment { get; set; }

    /// <summary>Only Approved exercises are used in plans and shown to everyone.</summary>
    public ExerciseStatus Status { get; set; } = ExerciseStatus.Pending;
}
