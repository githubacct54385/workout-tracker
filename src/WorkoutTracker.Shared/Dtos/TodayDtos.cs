using System.Text.Json.Serialization;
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
/// <param name="IsComplete">True on a training day when every planned set is logged.</param>
/// <param name="Week">Monday to Sunday of this week, each marked done, missed, today, coming up or rest.</param>
/// <param name="UpNext">The next day with training after today (within a week), read-only; null when there is none.</param>
/// <param name="Finish">When <paramref name="IsComplete"/>, the stats for the "Workout complete" screen; otherwise null.</param>
/// <param name="RecentWork">On a rest day, what was logged in the last few days, for the muscle map; otherwise empty.</param>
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
    NextTrainingDayDto? NextTrainingDay,
    bool IsComplete,
    IReadOnlyList<WeekDayDto> Week,
    DayPreviewDto? UpNext,
    FinishStatsDto? Finish,
    IReadOnlyList<RecentWorkDto> RecentWork);

/// <summary>One exercise done on a recent day.</summary>
/// <param name="Date">The day.</param>
/// <param name="Name">The exercise's name.</param>
/// <param name="MainMuscle">Its main muscle.</param>
/// <param name="HelperMuscles">Muscles that help.</param>
/// <param name="Sets">Sets logged that day.</param>
public sealed record RecentWorkDto(
    DateOnly Date, string Name, MuscleGroup MainMuscle, IReadOnlyList<MuscleGroup> HelperMuscles, int Sets);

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
/// <param name="IsDone">True when the sets logged today reach the planned number of sets.</param>
/// <param name="EarlierSets">Sets done in this place before a swap; <c>Sets</c> is what is left after them.</param>
/// <param name="EarlierName">What those sets were done with.</param>
/// <param name="Swaps">What can take its place today.</param>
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
    bool MissedRepsLastTime,
    bool IsDone,
    int EarlierSets = 0,
    string? EarlierName = null,
    IReadOnlyList<SwapOptionDto>? Swaps = null);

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

/// <summary>How a day of this week shows on the week strip.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<WeekDayStatus>))]
public enum WeekDayStatus
{
    /// <summary>An earlier training day with at least one set logged.</summary>
    Done,

    /// <summary>An earlier training day with no set logged.</summary>
    Missed,

    /// <summary>Today, training or not.</summary>
    Today,

    /// <summary>A later training day; it can be previewed.</summary>
    Upcoming,

    /// <summary>A day with no training.</summary>
    Rest,
}

/// <summary>One day on the week strip.</summary>
/// <param name="Date">Its date.</param>
/// <param name="Status">Done, missed, today, coming up or rest.</param>
/// <param name="Name">The plan day's name, for example "Lower body"; null on a rest day.</param>
public sealed record WeekDayDto(DateOnly Date, WeekDayStatus Status, string? Name);

/// <summary>
/// A coming-up training day, read-only (GET /api/today/preview/{date}, and
/// "up next" on today's workout).
/// </summary>
/// <param name="Date">Its date.</param>
/// <param name="Name">The plan day's name, for example "Lower body".</param>
/// <param name="ExerciseCount">How many exercises it has.</param>
/// <param name="SetsTotal">How many sets it has in all.</param>
/// <param name="EstimatedMinutes">A rough duration in minutes.</param>
/// <param name="Exercises">Its exercises in order.</param>
public sealed record DayPreviewDto(
    DateOnly Date,
    string Name,
    int ExerciseCount,
    int SetsTotal,
    int EstimatedMinutes,
    IReadOnlyList<PreviewExerciseDto> Exercises);

/// <summary>One exercise of a previewed day.</summary>
/// <param name="Name">The exercise's name.</param>
/// <param name="Equipment">Every item of equipment it needs; empty for bodyweight.</param>
/// <param name="Sets">Number of sets.</param>
/// <param name="MinReps">The low end of the rep range.</param>
/// <param name="MaxReps">The high end of the rep range.</param>
/// <param name="WeightLb">The plan's weight, else the weight from the last time before that day; null when there is none.</param>
/// <param name="MainMuscle">The main muscle group it trains.</param>
/// <param name="HelperMuscles">Other muscle groups that help.</param>
public sealed record PreviewExerciseDto(
    string Name,
    IReadOnlyList<Equipment> Equipment,
    int Sets,
    int MinReps,
    int MaxReps,
    decimal? WeightLb,
    MuscleGroup MainMuscle,
    IReadOnlyList<MuscleGroup> HelperMuscles);

/// <summary>The stats on the "Workout complete" screen.</summary>
/// <param name="SetsDone">Sets logged today for the day's exercises, extra sets included.</param>
/// <param name="TotalWeightLb">Reps × weight of those sets, in pounds; bodyweight sets count 0.</param>
/// <param name="Minutes">Minutes from the first set logged today to the last, rounded.</param>
/// <param name="PersonalBests">Exercises where today's heaviest weight beats every earlier workout.</param>
public sealed record FinishStatsDto(
    int SetsDone,
    decimal TotalWeightLb,
    int Minutes,
    IReadOnlyList<PersonalBestDto> PersonalBests);

/// <summary>A new personal best: today's heaviest weight on an exercise beats every earlier workout.</summary>
/// <param name="ExerciseId">The exercise in the library.</param>
/// <param name="Name">The exercise's name.</param>
/// <param name="WeightLb">Today's heaviest weight, in pounds.</param>
/// <param name="PreviousBestLb">The heaviest weight before today, in pounds.</param>
public sealed record PersonalBestDto(Guid ExerciseId, string Name, decimal WeightLb, decimal PreviousBestLb);

/// <summary>
/// An earlier day, read-only (GET /api/today/past/{date}): what the user
/// logged that day, from the week strip.
/// </summary>
/// <param name="Date">Its date.</param>
/// <param name="Status">Done (sets were logged), Missed (a training day with none) or Rest.</param>
/// <param name="Name">The plan day's name, for example "Upper body"; "Workout" for sets logged on a rest day; "Rest day" otherwise.</param>
/// <param name="SetsPlanned">How many sets the plan had that day; 0 on a rest day.</param>
/// <param name="Exercises">The exercises with sets logged, in the plan's order, then any others in the order they were started.</param>
/// <param name="Stats">Sets, weight lifted, minutes and personal bests for the day; null when nothing was logged.</param>
public sealed record PastDayDto(
    DateOnly Date,
    WeekDayStatus Status,
    string Name,
    int SetsPlanned,
    IReadOnlyList<PastExerciseDto> Exercises,
    FinishStatsDto? Stats);

/// <summary>One exercise of an earlier day, with the sets logged.</summary>
/// <param name="ExerciseId">The exercise in the library.</param>
/// <param name="Name">The exercise's name.</param>
/// <param name="Equipment">Every item of equipment it needs; empty for bodyweight.</param>
/// <param name="Sets">The sets logged, by set number.</param>
/// <param name="IsPersonalBest">True when that day's heaviest weight beat every workout before it.</param>
/// <param name="MainMuscle">The main muscle group it trains.</param>
/// <param name="HelperMuscles">Other muscle groups that help.</param>
public sealed record PastExerciseDto(
    Guid ExerciseId,
    string Name,
    IReadOnlyList<Equipment> Equipment,
    IReadOnlyList<LoggedSetDto> Sets,
    bool IsPersonalBest,
    MuscleGroup MainMuscle,
    IReadOnlyList<MuscleGroup> HelperMuscles);
