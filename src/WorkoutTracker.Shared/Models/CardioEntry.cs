namespace WorkoutTracker.Shared.Models;

/// <summary>
/// A logged cardio activity. Syncs like <see cref="SetLog"/>: the later
/// <see cref="UpdatedAt"/> wins, and deletions are kept via <see cref="DeletedAt"/>.
/// </summary>
public class CardioEntry
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public DateOnly Date { get; set; }

    public CardioType Type { get; set; }

    public int DurationMinutes { get; set; }

    /// <summary>Distance in miles; null when not recorded.</summary>
    public decimal? DistanceMiles { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }
}
