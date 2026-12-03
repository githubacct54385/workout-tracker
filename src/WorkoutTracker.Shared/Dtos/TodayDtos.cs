using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Shared.Dtos;

/// <summary>
/// The signed-in user's workout for their local date (GET /api/today). On a
/// rest day <see cref="IsRestDay"/> is true, <see cref="Exercises"/> is empty
/// and <see cref="NextTrainingDay"/> says when the next workout is.
/// </summary>
/// <param name="Date">The user's local date the workout is for.</param>
/// <param name="IsRestDay">True when the plan has no training on this weekday.</param>
/// <param name="Name">The plan day's name, for example "Full body"; "Rest day" on a rest day.</param>
/// <param name="Summary">The name and the day's main muscles, for example "Push day: chest, shoulders, triceps"; null on a rest day.</param>
/// <param name="ExerciseCount">How many exercises the day has.</param>
/// <param name="SetsTotal">How many sets the day has in all.</param>
/// <param name="SetsDone">Sets logged today, counting at most the planned sets of each exercise.</param>
/// <param name="EstimatedMinutes">A rough duration in minutes; see WorkoutDuration in the API for the rule.</param>
/// <param name="Exercises">The day's exercises in order.</param>
/// <param name="NextTrainingDay">On a rest day, the next day with training; otherwise null.</param>
public sealed record TodayDto(
    DateOnly Date,
    bool IsRestDay,
    string Name,
    string? Summary,
    int ExerciseCount,
    int SetsTotal,
    int SetsDone,
    int EstimatedMinutes,
    IReadOnlyList<TodayExerciseDto> Exercises,
    NextTrainingDayDto? NextTrainingDay);

/// <summary>The next day with training after a rest day.</summary>
/// <param name="Date">Its date.</param>
/// <param name="Name">Its plan day's name, for example "Full body".</param>
public sealed record NextTrainingDayDto(DateOnly Date, string Name);

/// <summary>One exercise of today's workout.</summary>
/// <param name="PlannedExerciseId">The planned exercise's ID (what a logged set points to).</param>
/// <param name="ExerciseId">The exercise in the library.</param>
/// <param name="Name">The exercise's name.</param>
/// <param name="Equipment">Every item of equipment it needs, for example Dumbbell and Bench; empty for bodyweight.</param>
/// <param name="MainMuscle">The main muscle group it trains.</param>
/// <param name="HelperMuscles">Other muscle groups that help.</param>
/// <param name="Order">Position within the day, starting at 1.</param>
/// <param name="Sets">Number of sets.</param>
/// <param name="MinReps">The low end of the rep range, from the plan's focus.</param>
/// <param name="MaxReps">The high end of the rep range. Equal to <paramref name="MinReps"/> for a single number.</param>
/// <param name="WeightLb">
/// Target weight in pounds: the plan's weight, else the weight from last time
/// (the weight of its last set); null when there is none yet.
/// </param>
/// <param name="LastTime">The sets from the most recent earlier session with this exercise; null when there is none.</param>
/// <param name="LoggedSets">The sets of this exercise already logged today, in order.</param>
/// <param name="Suggestion">
/// Before the first set today, when last time hit every rep: the choice to go
/// up (#27). Null otherwise.
/// </param>
/// <param name="MissedRepsLastTime">
/// Before the first set today, true when last time missed reps, so the page
/// says "Same weight today" instead of suggesting more.
/// </param>
public sealed record TodayExerciseDto(
    Guid PlannedExerciseId,
    Guid ExerciseId,
    string Name,
    IReadOnlyList<Equipment> Equipment,
    MuscleGroup MainMuscle,
    IReadOnlyList<MuscleGroup> HelperMuscles,
    int Order,
    int Sets,
    int MinReps,
    int MaxReps,
    decimal? WeightLb,
    LastTimeDto? LastTime,
    IReadOnlyList<LoggedSetDto> LoggedSets,
    WeightSuggestionDto? Suggestion,
    bool MissedRepsLastTime);

/// <summary>
/// The suggestion to go up on an exercise (#27): last time every rep was hit.
/// Weighted exercises get two heavier weights; bodyweight exercises get more
/// reps per set instead. The steps are in the user's unit, so the buttons
/// show round numbers (22.5 lb, or 11 kg).
/// </summary>
/// <param name="LastWeightLb">Last time's weight in pounds ("Stay"); null for bodyweight.</param>
/// <param name="LastReps">Last time's reps per set (its lowest set).</param>
/// <param name="SmallStepLb">The small step up, in pounds; null for bodyweight, or past the weight limit.</param>
/// <param name="BiggerStepLb">The bigger step up, in pounds; null for bodyweight, or past the weight limit.</param>
/// <param name="SmallStepReps">For bodyweight: reps per set one step up; otherwise null.</param>
/// <param name="BiggerStepReps">For bodyweight: reps per set two steps up; otherwise null.</param>
/// <param name="StaysInARow">How many times in a row every rep was hit and the user stayed at the same weight.</param>
/// <param name="IsQuiet">True after 3 Stays in a row: show a quieter line instead of the card.</param>
public sealed record WeightSuggestionDto(
    decimal? LastWeightLb,
    int LastReps,
    decimal? SmallStepLb,
    decimal? BiggerStepLb,
    int? SmallStepReps,
    int? BiggerStepReps,
    int StaysInARow,
    bool IsQuiet);

/// <summary>What the user did on an exercise the last time they did it.</summary>
/// <param name="Date">The date of that session.</param>
/// <param name="Sets">Its sets, in order.</param>
public sealed record LastTimeDto(DateOnly Date, IReadOnlyList<LoggedSetDto> Sets);

/// <summary>A logged set.</summary>
/// <param name="Id">The set's ID.</param>
/// <param name="SetNumber">Position of the set for its exercise in the session, starting at 1.</param>
/// <param name="Reps">Reps done.</param>
/// <param name="WeightLb">Weight in pounds; null for a bodyweight set.</param>
public sealed record LoggedSetDto(Guid Id, int SetNumber, int Reps, decimal? WeightLb);
