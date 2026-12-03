namespace WorkoutTracker.Shared.Dtos;

/// <summary>
/// Returned by the API health endpoint so callers can check the service is up.
/// </summary>
public sealed record HealthResponse(string Status)
{
    public const string Healthy = "Healthy";

    public static HealthResponse Ok() => new(Healthy);
}
