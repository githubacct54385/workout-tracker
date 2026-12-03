using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Shared.Dtos;

/// <summary>An approved exercise from the shared library.</summary>
/// <param name="Id">The exercise's ID.</param>
/// <param name="Name">Its name.</param>
/// <param name="Description">How to do it.</param>
/// <param name="Kind">Strength or cardio.</param>
/// <param name="MuscleGroup">The main muscle group it trains.</param>
/// <param name="HelperMuscles">Other muscle groups that help.</param>
/// <param name="Equipment">Every item of equipment it needs, for example Dumbbell and Bench; empty for bodyweight.</param>
public sealed record ExerciseDto(
    Guid Id,
    string Name,
    string Description,
    ExerciseKind Kind,
    MuscleGroup MuscleGroup,
    IReadOnlyList<MuscleGroup> HelperMuscles,
    IReadOnlyList<Equipment> Equipment);
