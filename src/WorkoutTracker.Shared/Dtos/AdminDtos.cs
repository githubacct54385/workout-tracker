namespace WorkoutTracker.Shared.Dtos;

public sealed record AccountResponse(Guid Id, string Email);

/// <summary>The path of a reset link, to be added to the site's address.</summary>
public sealed record ResetLinkResponse(string Path);
