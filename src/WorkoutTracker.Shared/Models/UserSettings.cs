namespace WorkoutTracker.Shared.Models;

/// <summary>
/// A user's display preferences. Values are always stored in pounds and miles;
/// the front end converts them on screen using these units.
/// </summary>
public class UserSettings
{
    public Guid UserId { get; set; }

    public WeightUnit WeightUnit { get; set; } = WeightUnit.Lb;

    public DistanceUnit DistanceUnit { get; set; } = DistanceUnit.Miles;
}
