namespace WorkoutTracker.Shared.Models;

/// <summary>
/// A user's request to add an exercise to the library. The exercise itself is
/// created with status Pending; the maintainer then approves or rejects it.
/// </summary>
public class ExerciseSubmission
{
    public Guid Id { get; set; }

    public Guid ExerciseId { get; set; }

    public Guid SubmittedByUserId { get; set; }

    public DateTimeOffset SubmittedAt { get; set; }

    public DateTimeOffset? ReviewedAt { get; set; }

    public string? ReviewNote { get; set; }
}
