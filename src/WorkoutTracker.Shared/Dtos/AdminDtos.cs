using System.ComponentModel.DataAnnotations;

namespace WorkoutTracker.Shared.Dtos;

public sealed record AccountResponse(Guid Id, string Email);

/// <summary>The path of a reset link, to be added to the site's address.</summary>
public sealed record ResetLinkResponse(string Path);

public sealed class CreateInviteRequest
{
    public const int NoteLength = 100;

    [MaxLength(NoteLength)]
    public string? Note { get; set; }
}

/// <summary>A new code, shown this once.</summary>
public sealed record CreatedInviteResponse(string Code);

public enum InviteStatus
{
    Unused,
    Used,
    Expired,
}

public sealed record InviteResponse(Guid Id, string? Note, DateTimeOffset CreatedAt, InviteStatus Status);
