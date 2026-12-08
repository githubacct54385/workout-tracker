using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Shared.Dtos;

/// <summary>An exercise that can take another's place today.</summary>
/// <param name="IsPlanned">True for the exercise the plan has, offered after a swap.</param>
/// <param name="ExerciseId">The exercise.</param>
/// <param name="Name">Its name.</param>
/// <param name="Equipment">What it needs; empty for bodyweight.</param>
/// <param name="HelperMuscles">Muscles that help. This and what follows are filled in on today's workout, so a swap can be shown offline.</param>
/// <param name="WeightLb">Its target weight in this place, in pounds; null when there is none.</param>
/// <param name="LastTime">Its sets from the most recent earlier session; null when there is none.</param>
public sealed record SwapOptionDto(
    Guid ExerciseId,
    string Name,
    IReadOnlyList<Equipment> Equipment,
    bool IsPlanned,
    IReadOnlyList<MuscleGroup>? HelperMuscles = null,
    decimal? WeightLb = null,
    LastTimeDto? LastTime = null);

/// <summary>Does another exercise in a planned exercise's place.</summary>
/// <param name="ExerciseId">The exercise to do instead.</param>
/// <param name="FromNowOn">False changes today only; true also changes the plan for this weekday.</param>
public sealed record SwapExerciseRequest(Guid ExerciseId, bool FromNowOn = false);
