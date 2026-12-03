using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Shared.Dtos;

/// <summary>
/// The signed-in user's display units. It has no user ID on purpose: the API
/// always takes the user from the sign-in cookie, never from the request.
/// </summary>
public sealed record UserSettingsDto(WeightUnit WeightUnit, DistanceUnit DistanceUnit);
