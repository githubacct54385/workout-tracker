using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Api.Data;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Repositories;

/// <summary>
/// Data access for workout plans. Every method takes the owner's user ID and
/// only reads or changes that user's plans.
/// </summary>
public interface IWorkoutPlanRepository
{
    /// <summary>True when the user has a plan with no end date.</summary>
    Task<bool> HasOpenPlanAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>How many plans the user has ever had.</summary>
    Task<int> CountAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>The plan that applies on a date, with its days and exercises; null when none does.</summary>
    Task<WorkoutPlan?> GetForDateAsync(Guid userId, DateOnly date, CancellationToken cancellationToken);

    /// <summary>The plan with no end date when it starts after a date (a regenerated plan that starts tomorrow).</summary>
    Task<WorkoutPlan?> GetStartingAfterAsync(Guid userId, DateOnly date, CancellationToken cancellationToken);

    /// <summary>The newest plan with no end date, which applies from now on; null when there is none.</summary>
    Task<WorkoutPlan?> GetOpenAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Plans that apply on at least one day from <paramref name="from"/> to <paramref name="to"/>, with their days and exercises.</summary>
    Task<List<WorkoutPlan>> GetApplyingBetweenAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken);

    /// <summary>
    /// Plans that still apply on or after a date (no end date, or one on or
    /// after it). They are tracked, so changes are saved by <see cref="AddAsync"/>.
    /// </summary>
    Task<List<WorkoutPlan>> GetApplyingOnOrAfterForUpdateAsync(Guid userId, DateOnly date, CancellationToken cancellationToken);

    /// <summary>Adds a plan and saves it together with changes to plans loaded for update, in one transaction.</summary>
    Task AddAsync(WorkoutPlan plan, CancellationToken cancellationToken);

    /// <summary>A planned exercise on one of the user's plans, with that plan's focus; null when the user has none with this ID.</summary>
    Task<PlannedExerciseInPlan?> GetPlannedExerciseAsync(Guid userId, Guid plannedExerciseId, CancellationToken cancellationToken);
}

/// <summary>A planned exercise and the focus of the plan it is on.</summary>
public sealed record PlannedExerciseInPlan(PlannedExercise Exercise, PlanFocus Focus);

public sealed class WorkoutPlanRepository(AppDbContext db) : IWorkoutPlanRepository
{
    public Task<bool> HasOpenPlanAsync(Guid userId, CancellationToken cancellationToken) =>
        db.WorkoutPlans.AnyAsync(p => p.UserId == userId && p.EndedOn == null, cancellationToken);

    public Task<int> CountAsync(Guid userId, CancellationToken cancellationToken) =>
        db.WorkoutPlans.CountAsync(p => p.UserId == userId, cancellationToken);

    public Task<WorkoutPlan?> GetForDateAsync(Guid userId, DateOnly date, CancellationToken cancellationToken) =>
        WithDays()
            .Where(p => p.UserId == userId
                && p.StartsOn <= date
                && (p.EndedOn == null || p.EndedOn >= date))
            .OrderByDescending(p => p.StartsOn)
            .ThenByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<WorkoutPlan?> GetStartingAfterAsync(Guid userId, DateOnly date, CancellationToken cancellationToken) =>
        WithDays()
            .Where(p => p.UserId == userId && p.EndedOn == null && p.StartsOn > date)
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<WorkoutPlan?> GetOpenAsync(Guid userId, CancellationToken cancellationToken) =>
        WithDays()
            .Where(p => p.UserId == userId && p.EndedOn == null)
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<WorkoutPlan>> GetApplyingBetweenAsync(
        Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        WithDays()
            .Where(p => p.UserId == userId && p.StartsOn <= to && (p.EndedOn == null || p.EndedOn >= from))
            .ToListAsync(cancellationToken);

    public Task<List<WorkoutPlan>> GetApplyingOnOrAfterForUpdateAsync(
        Guid userId, DateOnly date, CancellationToken cancellationToken) =>
        db.WorkoutPlans
            .Where(p => p.UserId == userId && (p.EndedOn == null || p.EndedOn >= date))
            .ToListAsync(cancellationToken);

    public async Task AddAsync(WorkoutPlan plan, CancellationToken cancellationToken)
    {
        db.WorkoutPlans.Add(plan);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<PlannedExerciseInPlan?> GetPlannedExerciseAsync(
        Guid userId, Guid plannedExerciseId, CancellationToken cancellationToken)
    {
        var found = await (
            from exercise in db.PlannedExercises.AsNoTracking()
            join day in db.PlanDays on exercise.PlanDayId equals day.Id
            join plan in db.WorkoutPlans on day.WorkoutPlanId equals plan.Id
            where exercise.Id == plannedExerciseId && plan.UserId == userId
            select new { Exercise = exercise, plan.Focus })
            .SingleOrDefaultAsync(cancellationToken);
        return found is null ? null : new PlannedExerciseInPlan(found.Exercise, found.Focus);
    }

    private IQueryable<WorkoutPlan> WithDays() =>
        db.WorkoutPlans
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.Days)
            .ThenInclude(d => d.Exercises);
}
