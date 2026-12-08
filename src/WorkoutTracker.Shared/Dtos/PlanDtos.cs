using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Shared.Dtos;

/// <summary>What the user picks when creating or regenerating a plan.</summary>
/// <param name="Focus">The goal the plan is built around.</param>
/// <param name="TrainingDays">The weekdays the user trains; 2 to 6 different days.</param>
/// <param name="Equipment">The equipment the user has. Bodyweight is always included. An exercise is only used when the user has every item it needs.</param>
/// <param name="MinutesPerWorkout">
/// How long each workout can be, one of <see cref="WorkoutLengths.Minutes"/>. When
/// left out, each day gets the focus's standard number of exercises and sets.
/// </param>
public sealed record PlanChoicesRequest(
    PlanFocus Focus,
    IReadOnlyList<DayOfWeek> TrainingDays,
    IReadOnlyList<Equipment> Equipment,
    int? MinutesPerWorkout = null);

/// <summary>A user's plan, with its training days and exercises.</summary>
/// <param name="Id">The plan's ID.</param>
/// <param name="Focus">The goal the plan is built around; it decides sets and the rep range.</param>
/// <param name="DaysPerWeek">How many training days the plan has each week.</param>
/// <param name="StartsOn">The first day the plan applies.</param>
/// <param name="EndedOn">The last day the plan applies; null while it has no end.</param>
/// <param name="Days">Training days, Monday first. Days not listed are rest days.</param>
/// <param name="MinutesPerWorkout">How long each workout can be, as picked; null when none was picked.</param>
public sealed record PlanDto(
    Guid Id,
    PlanFocus Focus,
    int DaysPerWeek,
    DateOnly StartsOn,
    DateOnly? EndedOn,
    IReadOnlyList<PlanDayDto> Days,
    int? MinutesPerWorkout = null);

/// <summary>One training day of a plan.</summary>
/// <param name="Id">The plan day's ID.</param>
/// <param name="DayOfWeek">The weekday it is trained on.</param>
/// <param name="Name">For example "Upper body".</param>
/// <param name="Exercises">Its exercises in order.</param>
/// <param name="EstimatedMinutes">A rough duration in minutes.</param>
public sealed record PlanDayDto(
    Guid Id,
    DayOfWeek DayOfWeek,
    string Name,
    IReadOnlyList<PlannedExerciseDto> Exercises,
    int EstimatedMinutes = 0);

/// <summary>An exercise on a plan day.</summary>
/// <param name="Id">The planned exercise's ID (what a logged set points to).</param>
/// <param name="ExerciseId">The exercise in the library.</param>
/// <param name="Name">The exercise's name.</param>
/// <param name="MuscleGroup">The main muscle group the exercise trains.</param>
/// <param name="Equipment">Every item of equipment the exercise needs; empty for bodyweight.</param>
/// <param name="Order">Position within the day, starting at 1.</param>
/// <param name="Sets">Number of sets.</param>
/// <param name="RepsLow">The low end of the rep range; the reps stored on the plan.</param>
/// <param name="RepsHigh">The high end of the rep range, from the plan's focus. Equal to <paramref name="RepsLow"/> for a single number.</param>
/// <param name="WeightLb">Target weight in pounds; null until weight suggestions exist, and for bodyweight exercises.</param>
public sealed record PlannedExerciseDto(
    Guid Id,
    Guid ExerciseId,
    string Name,
    MuscleGroup MuscleGroup,
    IReadOnlyList<Equipment> Equipment,
    int Order,
    int Sets,
    int RepsLow,
    int RepsHigh,
    decimal? WeightLb);

/// <summary>An exercise that can be added to a plan day.</summary>
public sealed record AddableExerciseDto(
    Guid ExerciseId, string Name, MuscleGroup MuscleGroup, IReadOnlyList<Equipment> Equipment);

/// <summary>Adds an exercise to a plan day.</summary>
public sealed record AddExerciseRequest(Guid ExerciseId);
