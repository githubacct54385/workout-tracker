namespace WorkoutTracker.Shared.Models;

/// <summary>
/// An exercise a user swapped in for one day only. The plan keeps the original,
/// so the next time that day comes round it shows again.
/// </summary>
public class ExerciseSwap
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public DateOnly Date { get; set; }

    public Guid PlannedExerciseId { get; set; }

    /// <summary>The exercise done instead of the planned one.</summary>
    public Guid ExerciseId { get; set; }
}
