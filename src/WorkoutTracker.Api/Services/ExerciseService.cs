using WorkoutTracker.Api.Repositories;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Api.Services;

/// <summary>Lists the exercises everyone can use: the Approved ones.</summary>
public sealed class ExerciseService(IExerciseRepository repository)
{
    public async Task<IReadOnlyList<ExerciseDto>> GetApprovedAsync(CancellationToken cancellationToken)
    {
        var exercises = await repository.GetApprovedAsync(cancellationToken);
        return
        [
            .. exercises.Select(e => new ExerciseDto(
                e.Id,
                e.Name,
                e.Description,
                e.Kind,
                e.MuscleGroup,
                [.. e.HelperMuscles.Select(h => h.MuscleGroup).Order()],
                [.. e.Equipment.Select(x => x.Equipment).Order()])),
        ];
    }
}
