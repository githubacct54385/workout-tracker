using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Api.Data;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Repositories;

/// <summary>Data access for the shared exercise library.</summary>
public interface IExerciseRepository
{
    /// <summary>Approved exercises with their helper muscles, sorted by name.</summary>
    Task<List<Exercise>> GetApprovedAsync(CancellationToken cancellationToken);

    /// <summary>The exercises with these IDs, whatever their status, with their helper muscles.</summary>
    Task<List<Exercise>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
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

    public Task<List<Exercise>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        db.Exercises
            .AsNoTracking()
            .Include(e => e.HelperMuscles)
            .Where(e => ids.Contains(e.Id))
            .ToListAsync(cancellationToken);
}
