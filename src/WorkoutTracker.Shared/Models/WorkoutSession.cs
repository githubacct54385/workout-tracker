namespace WorkoutTracker.Shared.Models;

/// <summary>
/// A user's workout on one day. There is at most one session per user per
/// date: when another device syncs a session for the same day, its set logs
/// are merged into the existing session.
/// </summary>
public class WorkoutSession
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public DateOnly Date { get; set; }

    /// <summary>The plan day this session followed; null for an unplanned workout.</summary>
    public Guid? PlanDayId { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public List<SetLog> SetLogs { get; set; } = [];
}
