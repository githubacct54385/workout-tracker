namespace WorkoutTracker.Shared.Models;

/// <summary>How muscle groups and equipment are written for people, in lower case.</summary>
public static class DisplayNames
{
    /// <summary>For example "upper back" or "chest".</summary>
    public static string Muscle(MuscleGroup muscle) => muscle switch
    {
        MuscleGroup.UpperBack => "upper back",
        MuscleGroup.LowerBack => "lower back",
        MuscleGroup.FullBody => "full body",
        _ => muscle.ToString().ToLowerInvariant(),
    };

    /// <summary>For example "dumbbell", "resistance band", or "bodyweight" for no equipment.</summary>
    public static string Equipment(Equipment equipment) => equipment switch
    {
        Models.Equipment.None => "bodyweight",
        Models.Equipment.ResistanceBand => "resistance band",
        Models.Equipment.SquatRack => "squat rack",
        Models.Equipment.PullUpBar => "pull-up bar",
        _ => equipment.ToString().ToLowerInvariant(),
    };
}
