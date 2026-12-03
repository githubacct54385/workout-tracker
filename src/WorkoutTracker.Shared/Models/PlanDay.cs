namespace WorkoutTracker.Shared.Models;

/// <summary>One training day in a plan. Days with no PlanDay are rest days.</summary>
public class PlanDay
{
    public Guid Id { get; set; }

    public Guid WorkoutPlanId { get; set; }

    public DayOfWeek DayOfWeek { get; set; }

    /// <summary>Display name, for example "Upper body".</summary>
    public required string Name { get; set; }

    public List<PlannedExercise> Exercises { get; set; } = [];
}
