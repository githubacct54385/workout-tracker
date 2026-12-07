namespace WorkoutTracker.Api.Email;

/// <summary>
/// The mail server, from the <c>Email__*</c> environment variables. Without
/// them the "forgot password" feature is off. Never committed to the repository.
/// </summary>
public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string? Host { get; set; }

    /// <summary>The mail server's port. The connection is always encrypted.</summary>
    public int Port { get; set; } = 587;

    public string? Username { get; set; }

    public string? Password { get; set; }

    public string? From { get; set; }

    /// <summary>
    /// The site's own address, used in emailed links. Taken from settings, not
    /// from the request, so nobody can make a link point somewhere else.
    /// </summary>
    public Uri? PublicUrl { get; set; }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(From) && PublicUrl is not null;
}
