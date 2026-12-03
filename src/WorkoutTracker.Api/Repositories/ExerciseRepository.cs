using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Api.Data;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Repositories;

/// <summary>Data access for the shared exercise library.</summary>
public interface IExerciseRepository
{
    /// <summary>Approved exercises with their helper muscles, sorted by name.</summary>
    Task<List<Exercise>> GetApprovedAsync(CancellationToken cancellationToken);
}

public sealed class ExerciseRepository(AppDbContext db) : IExerciseRepository
{
    public Task<List<Exercise>> GetApprovedAsync(CancellationToken cancellationToken) =>
        db.Exercises
            .AsNoTracking()
            .Include(e => e.HelperMuscles)
            .Where(e => e.Status == ExerciseStatus.Approved)
            .OrderBy(e => e.Name)
            .ToListAsync(cancellationToken);
}
