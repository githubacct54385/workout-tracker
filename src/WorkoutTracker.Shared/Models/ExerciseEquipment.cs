namespace WorkoutTracker.Shared.Models;

/// <summary>One item of equipment an exercise needs.</summary>
public class ExerciseEquipment
{
    public Guid ExerciseId { get; set; }

    public Equipment Equipment { get; set; }
}
