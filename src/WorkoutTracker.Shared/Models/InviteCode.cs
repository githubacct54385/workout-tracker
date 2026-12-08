namespace WorkoutTracker.Shared.Models;

/// <summary>
/// A one-time code that lets one friend create an account while sign-ups are
/// closed. Only a hash of the code is kept.
/// </summary>
public class InviteCode
{
    public Guid Id { get; set; }

    public required string CodeHash { get; set; }

    /// <summary>Who the admin made it for.</summary>
    public string? Note { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? UsedAt { get; set; }

    /// <summary>The account it created; cleared if that account is deleted.</summary>
    public Guid? UsedByUserId { get; set; }
}
