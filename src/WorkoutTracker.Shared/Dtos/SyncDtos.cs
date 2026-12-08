using System.Text.Json.Serialization;

namespace WorkoutTracker.Shared.Dtos;

/// <summary>A set saved on a device while it was offline: new, changed or deleted.</summary>
/// <param name="Id">The set's ID, made on the device.</param>
/// <param name="Date">The date of the workout it was logged in.</param>
/// <param name="PlannedExerciseId">The planned exercise it was logged for; only used when the set is new.</param>
/// <param name="Reps">Reps done.</param>
/// <param name="WeightLb">Weight in pounds; null for a bodyweight set.</param>
/// <param name="CompletedAt">When the set was logged.</param>
/// <param name="UpdatedAt">When it was last saved on the device; the newest save wins.</param>
/// <param name="DeletedAt">When it was deleted; null while it counts.</param>
/// <param name="ExerciseId">The exercise done, for a new set; it may be one swapped in that day.</param>
public sealed record SyncSetDto(
    Guid Id,
    DateOnly Date,
    Guid PlannedExerciseId,
    int Reps,
    decimal? WeightLb,
    DateTimeOffset CompletedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? DeletedAt,
    Guid? ExerciseId = null);

/// <summary>A batch of sets to sync (POST /api/sync/sets).</summary>
public sealed record SyncSetsRequest(IReadOnlyList<SyncSetDto> Sets)
{
    /// <summary>The most sets one request can carry.</summary>
    public const int MaxSets = 200;
}

/// <summary>What happened to one synced set.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SyncStatus>))]
public enum SyncStatus
{
    /// <summary>The server now has this version.</summary>
    Saved,

    /// <summary>The server already had a save at least as new.</summary>
    Ignored,

    /// <summary>It can't be saved; sending it again won't help.</summary>
    Rejected,
}

/// <summary>One set's result.</summary>
public sealed record SyncSetResult(Guid Id, SyncStatus Status, string? Error);

/// <summary>The results of a sync, one per set sent.</summary>
public sealed record SyncSetsResponse(IReadOnlyList<SyncSetResult> Results);
