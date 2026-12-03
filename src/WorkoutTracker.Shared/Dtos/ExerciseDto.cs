using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Shared.Dtos;

/// <summary>An approved exercise from the shared library.</summary>
public sealed record ExerciseDto(
    Guid Id,
    string Name,
    string Description,
    ExerciseKind Kind,
    MuscleGroup MuscleGroup,
    IReadOnlyList<MuscleGroup> HelperMuscles,
    Equipment Equipment);
