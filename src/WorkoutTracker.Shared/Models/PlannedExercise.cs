namespace WorkoutTracker.Shared.Models;

/// <summary>An exercise prescribed on a plan day, with its target sets and reps.</summary>
public class PlannedExercise
{
    public Guid Id { get; set; }

    public Guid PlanDayId { get; set; }

    public Guid ExerciseId { get; set; }

    /// <summary>Position of the exercise within the day, starting at 1.</summary>
    public int Order { get; set; }

    public int Sets { get; set; }

    public int Reps { get; set; }

    /// <summary>Target weight in pounds; null for bodyweight exercises.</summary>
    public decimal? WeightLb { get; set; }
}
