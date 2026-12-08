using System.ComponentModel.DataAnnotations;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Shared.Dtos;

/// <summary>What an exercise is. How much to do comes from each person's goal and what they log.</summary>
public class ExerciseDetails
{
    public const int NameLength = 60;

    public const int DescriptionLength = 500;

    [Required(ErrorMessage = "Give the exercise a name.")]
    [StringLength(NameLength, MinimumLength = 3, ErrorMessage = "The name must be {2} to {1} characters.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Say how to do it.")]
    [MaxLength(DescriptionLength, ErrorMessage = "Keep it to {1} characters.")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Pick the main muscle.")]
    [EnumDataType(typeof(MuscleGroup))]
    public MuscleGroup? MuscleGroup { get; set; }

    public List<MuscleGroup> HelperMuscles { get; set; } = [];

    /// <summary>Everything needed. Empty means bodyweight.</summary>
    public List<Equipment> Equipment { get; set; } = [];
}

public sealed class ApproveSubmissionRequest : ExerciseDetails
{
    [MaxLength(RejectSubmissionRequest.NoteLength)]
    public string? Note { get; set; }
}

public sealed class RejectSubmissionRequest
{
    public const int NoteLength = 500;

    [MaxLength(NoteLength)]
    public string? Note { get; set; }
}

/// <summary>One of the signed-in user's own submissions.</summary>
public sealed record SubmissionResponse(
    Guid Id,
    string Name,
    string Description,
    MuscleGroup MuscleGroup,
    IReadOnlyList<MuscleGroup> HelperMuscles,
    IReadOnlyList<Equipment> Equipment,
    ExerciseStatus Status,
    string? Note);

/// <summary>A submission waiting for the admin.</summary>
public sealed record PendingSubmissionResponse(string SubmittedBy, SubmissionResponse Submission);
