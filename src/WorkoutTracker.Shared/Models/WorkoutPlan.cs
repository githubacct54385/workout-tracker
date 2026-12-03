namespace WorkoutTracker.Shared.Models;

/// <summary>
/// A user's weekly plan, built by rules from the exercise library.
/// Regenerating a plan sets <see cref="EndedOn"/> on the old plan to today and
/// starts the new plan tomorrow; past sessions are not changed.
/// </summary>
public class WorkoutPlan
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public PlanFocus Focus { get; set; }

    public int DaysPerWeek { get; set; }

    public DateOnly StartsOn { get; set; }

    /// <summary>Last day the plan applies; null while it is the current plan.</summary>
    public DateOnly? EndedOn { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public List<PlanDay> Days { get; set; } = [];
}
