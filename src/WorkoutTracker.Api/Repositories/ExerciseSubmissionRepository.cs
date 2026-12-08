using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Api.Data;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Repositories;

/// <summary>A submission with the exercise it asks for.</summary>
public sealed record SubmittedExercise(ExerciseSubmission Submission, Exercise Exercise, string SubmittedBy);

/// <summary>Data access for exercises users submit.</summary>
public interface IExerciseSubmissionRepository
{
    /// <summary>The user's own submissions, newest first.</summary>
    Task<List<SubmittedExercise>> GetForUserAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Every submission still waiting, oldest first.</summary>
    Task<List<SubmittedExercise>> GetPendingAsync(CancellationToken cancellationToken);

    /// <summary>A waiting submission, tracked so it can be changed.</summary>
    Task<SubmittedExercise?> FindPendingAsync(Guid submissionId, CancellationToken cancellationToken);

    /// <summary>
    /// Whether the name is taken by an approved exercise, or by one of the user's
    /// own that is still waiting. Other people's waiting ones are private.
    /// </summary>
    Task<bool> NameTakenAsync(string name, Guid? userId, Guid exceptExerciseId, CancellationToken cancellationToken);

    Task AddAsync(Exercise exercise, ExerciseSubmission submission, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);
}

public sealed class ExerciseSubmissionRepository(AppDbContext db) : IExerciseSubmissionRepository
{
    public async Task<List<SubmittedExercise>> GetForUserAsync(Guid userId, CancellationToken cancellationToken) =>
        [.. (await LoadAsync(db.ExerciseSubmissions.AsNoTracking().Where(s => s.SubmittedByUserId == userId), cancellationToken))
            .OrderByDescending(s => s.Submission.SubmittedAt)];

    public async Task<List<SubmittedExercise>> GetPendingAsync(CancellationToken cancellationToken) =>
        [.. (await LoadAsync(db.ExerciseSubmissions.AsNoTracking().Where(s => s.ReviewedAt == null), cancellationToken))
            .OrderBy(s => s.Submission.SubmittedAt)];

    public async Task<SubmittedExercise?> FindPendingAsync(Guid submissionId, CancellationToken cancellationToken) =>
        (await LoadAsync(
            db.ExerciseSubmissions.Where(s => s.Id == submissionId && s.ReviewedAt == null), cancellationToken))
        .SingleOrDefault();

    public async Task<bool> NameTakenAsync(
        string name, Guid? userId, Guid exceptExerciseId, CancellationToken cancellationToken)
    {
        var mine = db.ExerciseSubmissions.Where(s => s.SubmittedByUserId == userId).Select(s => s.ExerciseId);

        // Compared here, since SQLite only ignores case for plain English letters.
        var names = await db.Exercises
            .Where(e => e.Id != exceptExerciseId
                && (e.Status == ExerciseStatus.Approved || (e.Status == ExerciseStatus.Pending && mine.Contains(e.Id))))
            .Select(e => e.Name)
            .ToListAsync(cancellationToken);
        return names.Contains(name, StringComparer.OrdinalIgnoreCase);
    }

    public async Task AddAsync(Exercise exercise, ExerciseSubmission submission, CancellationToken cancellationToken)
    {
        db.Exercises.Add(exercise);
        db.ExerciseSubmissions.Add(submission);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task SaveAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    private async Task<List<SubmittedExercise>> LoadAsync(
        IQueryable<ExerciseSubmission> submissions, CancellationToken cancellationToken)
    {
        var found = await submissions.ToListAsync(cancellationToken);
        var ids = found.Select(s => s.ExerciseId).ToList();
        var users = found.Select(s => s.SubmittedByUserId).ToList();
        var exercises = await db.Exercises
            .AsSplitQuery()
            .Include(e => e.HelperMuscles)
            .Include(e => e.Equipment)
            .Where(e => ids.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, cancellationToken);
        var emails = await db.Users
            .Where(u => users.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Email!, cancellationToken);
        return [.. found.Select(s => new SubmittedExercise(s, exercises[s.ExerciseId], emails[s.SubmittedByUserId]))];
    }
}
