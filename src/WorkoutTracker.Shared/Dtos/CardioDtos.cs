using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Shared.Dtos;

/// <summary>
/// Logs (POST /api/cardio) or changes (PUT /api/cardio/{id}) a cardio entry.
/// The client makes a new entry's ID, so sending the same POST again never
/// logs it twice; a PUT takes the ID from the URL.
/// </summary>
/// <param name="Id">The entry's ID, made on the client.</param>
/// <param name="Date">The day it was done; not after the user's today.</param>
/// <param name="Type">Running, cycling or walking.</param>
/// <param name="DurationMinutes">How long, in minutes.</param>
/// <param name="DistanceMiles">Distance in miles; null when not recorded.</param>
public sealed record CardioRequest(Guid Id, DateOnly Date, CardioType Type, int DurationMinutes, decimal? DistanceMiles);

/// <summary>A logged cardio entry.</summary>
public sealed record CardioEntryDto(Guid Id, DateOnly Date, CardioType Type, int DurationMinutes, decimal? DistanceMiles);

/// <summary>The limits a cardio entry must stay within, shared by the API and the web page.</summary>
public static class CardioLimits
{
    /// <summary>The longest one entry can be: a whole day.</summary>
    public const int MaxMinutes = 1440;

    /// <summary>The farthest one entry can go, in miles.</summary>
    public const decimal MaxMiles = 1000m;
}
