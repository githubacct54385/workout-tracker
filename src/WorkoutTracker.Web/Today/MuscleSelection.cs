using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Web.Today;

/// <summary>What is tapped on a workout view: a muscle on the map, or an exercise in the list.</summary>
public sealed record MuscleSelection(MuscleGroup? Muscle, string? Exercise)
{
    public static readonly MuscleSelection None = new(null, null);

    public MuscleSelection Tap(MuscleGroup muscle) => Muscle == muscle ? None : new(muscle, null);

    public MuscleSelection Tap(string exercise) => Exercise == exercise ? None : new(null, exercise);

    /// <summary>With a muscle tapped, "picked" for the exercises that work it and "dimmed" for the rest.</summary>
    public string Css(string name, MuscleGroup main, IReadOnlyList<MuscleGroup> helpers) =>
        Muscle is { } muscle
            ? MuscleHeat.Works(new MuscleWork(name, main, helpers, 1), muscle) ? " picked" : " dimmed"
            : Exercise == name ? " picked" : "";
}
