namespace WorkoutTracker.Shared.Models;

/// <summary>
/// A user's weekly plan, built by rules from the exercise library.
/// When a plan is regenerated and the user has logged no set today, the new
/// plan starts today and the old plan's <see cref="EndedOn"/> is yesterday.
/// When at least one set is logged today, today stays on the old plan: its
/// <see cref="EndedOn"/> is today and the new plan starts tomorrow. Past
/// sessions and set logs are never changed.
/// </summary>
public class WorkoutPlan
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public PlanFocus Focus { get; set; }

    public int DaysPerWeek { get; set; }

    /// <summary>How long each workout can be, as picked; null when none was picked.</summary>
    public int? MinutesPerWorkout { get; set; }

    public DateOnly StartsOn { get; set; }

    /// <summary>Last day the plan applies; null while it is the current plan.</summary>
    public DateOnly? EndedOn { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public List<PlanDay> Days { get; set; } = [];
}
