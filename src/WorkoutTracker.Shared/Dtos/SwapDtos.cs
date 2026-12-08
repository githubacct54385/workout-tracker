using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Shared.Dtos;

/// <summary>An exercise that can take another's place today.</summary>
/// <param name="IsPlanned">True for the exercise the plan has, offered after a swap.</param>
/// <param name="ExerciseId">The exercise.</param>
/// <param name="Name">Its name.</param>
/// <param name="Equipment">What it needs; empty for bodyweight.</param>
public sealed record SwapOptionDto(Guid ExerciseId, string Name, IReadOnlyList<Equipment> Equipment, bool IsPlanned);

/// <summary>Does another exercise in a planned exercise's place.</summary>
/// <param name="ExerciseId">The exercise to do instead.</param>
/// <param name="FromNowOn">False changes today only; true also changes the plan for this weekday.</param>
public sealed record SwapExerciseRequest(Guid ExerciseId, bool FromNowOn = false);
