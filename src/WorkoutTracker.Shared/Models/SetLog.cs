namespace WorkoutTracker.Shared.Models;

/// <summary>
/// One completed set, stored as its own row. When the same set is saved on two
/// devices, the copy with the later <see cref="UpdatedAt"/> wins. A set deleted
/// offline keeps its row with <see cref="DeletedAt"/> set so the deletion syncs.
/// </summary>
public class SetLog
{
    public Guid Id { get; set; }

    /// <summary>Owner of the set, so synced sets can be checked without loading the session.</summary>
    public Guid UserId { get; set; }

    public Guid WorkoutSessionId { get; set; }

    public Guid ExerciseId { get; set; }

    /// <summary>The planned exercise this set was for; null for an unplanned set.</summary>
    public Guid? PlannedExerciseId { get; set; }

    /// <summary>Position of the set for this exercise in the session, starting at 1.</summary>
    public int SetNumber { get; set; }

    public int Reps { get; set; }

    /// <summary>Weight lifted in pounds; null for bodyweight sets.</summary>
    public decimal? WeightLb { get; set; }

    /// <summary>True when the user changed the weight or reps from the plan.</summary>
    public bool WasAdjusted { get; set; }

    public DateTimeOffset CompletedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }
}
