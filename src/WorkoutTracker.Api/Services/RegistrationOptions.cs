namespace WorkoutTracker.Api.Services;

/// <summary>
/// Whether new accounts can be created. Set with the environment variable
/// <c>Registration__Open=false</c> to close sign-ups, for example on the staging
/// site. Existing accounts can still log in. Open by default.
/// </summary>
public sealed class RegistrationOptions
{
    public const string SectionName = "Registration";

    public bool Open { get; set; } = true;
}
