namespace WorkoutTracker.Shared.Dtos;

/// <summary>
/// Logs one set of an exercise on today's workout (POST /api/sets). The client
/// makes the set's ID, so sending the same request again never logs it twice.
/// </summary>
/// <param name="Id">The new set's ID, made on the client.</param>
/// <param name="PlannedExerciseId">The exercise on today's workout the set is for.</param>
/// <param name="Reps">Reps done.</param>
/// <param name="WeightLb">Weight in pounds; null for a bodyweight exercise, required for the others.</param>
/// <param name="ExerciseId">The exercise done, when the device knows it; it may be one swapped in for today.</param>
public sealed record LogSetRequest(Guid Id, Guid PlannedExerciseId, int Reps, decimal? WeightLb, Guid? ExerciseId = null);

/// <summary>Changes the reps and weight of a logged set (PUT /api/sets/{id}).</summary>
/// <param name="Reps">Reps done.</param>
/// <param name="WeightLb">Weight in pounds; null for a bodyweight exercise, required for the others.</param>
public sealed record EditSetRequest(int Reps, decimal? WeightLb);

/// <summary>A logged set, as the set API returns it.</summary>
/// <param name="Id">The set's ID.</param>
/// <param name="Date">The date of the workout session the set belongs to.</param>
/// <param name="ExerciseId">The exercise in the library.</param>
/// <param name="PlannedExerciseId">The planned exercise it was logged for; null when that is gone.</param>
/// <param name="SetNumber">Position of the set for its exercise in the session, starting at 1.</param>
/// <param name="Reps">Reps done.</param>
/// <param name="WeightLb">Weight in pounds; null for a bodyweight set.</param>
/// <param name="WasAdjusted">True when the reps or weight differ from what the plan prescribed.</param>
/// <param name="CompletedAt">When the set was logged.</param>
/// <param name="DeletedAt">When the set was deleted; null while it counts.</param>
public sealed record SetLogDto(
    Guid Id,
    DateOnly Date,
    Guid ExerciseId,
    Guid? PlannedExerciseId,
    int SetNumber,
    int Reps,
    decimal? WeightLb,
    bool WasAdjusted,
    DateTimeOffset CompletedAt,
    DateTimeOffset? DeletedAt);

/// <summary>The limits a logged set must stay within, shared by the API and the web page.</summary>
public static class SetLimits
{
    /// <summary>The most reps one set can have.</summary>
    public const int MaxReps = 1000;

    /// <summary>The heaviest weight one set can have, in pounds.</summary>
    public const decimal MaxWeightLb = 2000m;
}
