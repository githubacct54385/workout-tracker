using WorkoutTracker.Api.Repositories;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Services;

/// <summary>
/// Exercises users submit. One stays Pending, out of everyone's plans, until the
/// admin approves or rejects it.
/// </summary>
public sealed class SubmissionService(IExerciseSubmissionRepository submissions, TimeProvider clock)
{
    public const int MaxPending = 5;

    public const string NameTaken = "There's already an exercise with that name.";

    public async Task<IReadOnlyList<SubmissionResponse>> GetMineAsync(Guid userId, CancellationToken cancellationToken) =>
        [.. (await submissions.GetForUserAsync(userId, cancellationToken)).Select(ToResponse)];

    /// <summary>Returns why the exercise was refused, or null if it was saved.</summary>
    public async Task<string?> SubmitAsync(Guid userId, ExerciseDetails details, CancellationToken cancellationToken)
    {
        var mine = await submissions.GetForUserAsync(userId, cancellationToken);
        if (mine.Count(s => s.Exercise.Status == ExerciseStatus.Pending) >= MaxPending)
        {
            return $"You have {MaxPending} exercises waiting for review. Wait for one to be reviewed first.";
        }

        var exercise = new Exercise { Id = Guid.NewGuid(), Name = string.Empty, Kind = ExerciseKind.Strength };
        if (await ApplyAsync(exercise, details, userId, cancellationToken) is { } refused)
        {
            return refused;
        }

        await submissions.AddAsync(
            exercise,
            new ExerciseSubmission
            {
                Id = Guid.NewGuid(),
                ExerciseId = exercise.Id,
                SubmittedByUserId = userId,
                SubmittedAt = clock.GetUtcNow(),
            },
            cancellationToken);
        return null;
    }

    public async Task<IReadOnlyList<PendingSubmissionResponse>> GetPendingAsync(CancellationToken cancellationToken) =>
        [.. (await submissions.GetPendingAsync(cancellationToken))
            .Select(s => new PendingSubmissionResponse(s.SubmittedBy, ToResponse(s)))];

    /// <summary>Approves with the admin's corrections. Found is false if nothing is waiting under that ID.</summary>
    public async Task<(bool Found, string? Refused)> ApproveAsync(
        Guid id, ApproveSubmissionRequest request, CancellationToken cancellationToken)
    {
        if (await submissions.FindPendingAsync(id, cancellationToken) is not { } waiting)
        {
            return (false, null);
        }

        if (await ApplyAsync(waiting.Exercise, request, null, cancellationToken) is { } refused)
        {
            return (true, refused);
        }

        await ReviewAsync(waiting, ExerciseStatus.Approved, request.Note, cancellationToken);
        return (true, null);
    }

    public async Task<bool> RejectAsync(Guid id, string? note, CancellationToken cancellationToken)
    {
        if (await submissions.FindPendingAsync(id, cancellationToken) is not { } waiting)
        {
            return false;
        }

        await ReviewAsync(waiting, ExerciseStatus.Rejected, note, cancellationToken);
        return true;
    }

    private Task ReviewAsync(
        SubmittedExercise waiting, ExerciseStatus status, string? note, CancellationToken cancellationToken)
    {
        waiting.Exercise.Status = status;
        waiting.Submission.ReviewedAt = clock.GetUtcNow();
        waiting.Submission.ReviewNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        return submissions.SaveAsync(cancellationToken);
    }

    // Checks the details and puts them on the exercise.
    private async Task<string?> ApplyAsync(
        Exercise exercise, ExerciseDetails details, Guid? userId, CancellationToken cancellationToken)
    {
        var name = details.Name.Trim();
        var main = details.MuscleGroup!.Value;
        if (name.Length < 3)
        {
            return "The name must be at least 3 characters.";
        }

        if (details.HelperMuscles.Any(m => !Enum.IsDefined(m) || m == MuscleGroup.FullBody)
            || details.Equipment.Any(e => !Enum.IsDefined(e)))
        {
            return "Pick muscles and equipment from the lists.";
        }

        if (await submissions.NameTakenAsync(name, userId, exercise.Id, cancellationToken))
        {
            return NameTaken;
        }

        exercise.Name = name;
        exercise.Description = details.Description.Trim();
        exercise.MuscleGroup = main;

        var helpers = details.HelperMuscles.Where(m => m != main).ToHashSet();
        exercise.HelperMuscles.RemoveAll(h => !helpers.Contains(h.MuscleGroup));
        exercise.HelperMuscles.AddRange(helpers
            .Except(exercise.HelperMuscles.Select(h => h.MuscleGroup))
            .Select(m => new ExerciseHelperMuscle { ExerciseId = exercise.Id, MuscleGroup = m }));

        var needs = details.Equipment.Where(e => e != Equipment.None).ToHashSet();
        exercise.Equipment.RemoveAll(e => !needs.Contains(e.Equipment));
        exercise.Equipment.AddRange(needs
            .Except(exercise.Equipment.Select(e => e.Equipment))
            .Select(e => new ExerciseEquipment { ExerciseId = exercise.Id, Equipment = e }));
        return null;
    }

    private static SubmissionResponse ToResponse(SubmittedExercise submitted) => new(
        submitted.Submission.Id,
        submitted.Exercise.Name,
        submitted.Exercise.Description,
        submitted.Exercise.MuscleGroup,
        [.. submitted.Exercise.HelperMuscles.Select(h => h.MuscleGroup).Order()],
        [.. submitted.Exercise.Equipment.Select(e => e.Equipment).Order()],
        submitted.Exercise.Status,
        submitted.Submission.ReviewNote);
}
