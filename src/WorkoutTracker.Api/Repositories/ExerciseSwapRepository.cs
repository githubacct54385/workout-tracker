using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Api.Data;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Repositories;

/// <summary>Data access for a user's one-day exercise swaps.</summary>
public interface IExerciseSwapRepository
{
    /// <summary>The user's swaps on a date: planned exercise ID to the exercise done instead.</summary>
    Task<Dictionary<Guid, Guid>> GetOnAsync(Guid userId, DateOnly date, CancellationToken cancellationToken);

    /// <summary>Saves the swap for a planned exercise on a date; a null exercise removes it.</summary>
    Task SetAsync(Guid userId, DateOnly date, Guid plannedExerciseId, Guid? exerciseId, CancellationToken cancellationToken);
}

public sealed class ExerciseSwapRepository(AppDbContext db) : IExerciseSwapRepository
{
    public Task<Dictionary<Guid, Guid>> GetOnAsync(Guid userId, DateOnly date, CancellationToken cancellationToken) =>
        db.ExerciseSwaps
            .AsNoTracking()
            .Where(s => s.UserId == userId && s.Date == date)
            .ToDictionaryAsync(s => s.PlannedExerciseId, s => s.ExerciseId, cancellationToken);

    public async Task SetAsync(
        Guid userId, DateOnly date, Guid plannedExerciseId, Guid? exerciseId, CancellationToken cancellationToken)
    {
        var swap = await db.ExerciseSwaps.SingleOrDefaultAsync(
            s => s.UserId == userId && s.Date == date && s.PlannedExerciseId == plannedExerciseId, cancellationToken);
        if (exerciseId is not { } replacement)
        {
            if (swap is not null)
            {
                db.ExerciseSwaps.Remove(swap);
            }
        }
        else if (swap is not null)
        {
            swap.ExerciseId = replacement;
        }
        else
        {
            db.ExerciseSwaps.Add(new ExerciseSwap
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Date = date,
                PlannedExerciseId = plannedExerciseId,
                ExerciseId = replacement,
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
