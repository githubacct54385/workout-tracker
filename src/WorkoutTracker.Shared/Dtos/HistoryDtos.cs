namespace WorkoutTracker.Shared.Dtos;

/// <summary>The user's streak (GET /api/history/streak).</summary>
/// <param name="Days">Days with a set logged in the current run; 0 when there is none.</param>
public sealed record StreakDto(int Days);

/// <summary>One page of past workouts, newest first (GET /api/history?page=1).</summary>
/// <param name="Page">The page, starting at 1.</param>
/// <param name="HasMore">True when there are older workouts.</param>
/// <param name="Workouts">The workouts on this page.</param>
public sealed record HistoryPageDto(int Page, bool HasMore, IReadOnlyList<HistoryWorkoutDto> Workouts);

/// <summary>One day with a set or cardio logged.</summary>
/// <param name="Date">Its date.</param>
/// <param name="Name">The plan day's name, or "Workout" for sets logged on a day with no training planned.</param>
/// <param name="Sets">Sets logged.</param>
/// <param name="TotalWeightLb">Reps × weight of those sets, in pounds; bodyweight sets count 0.</param>
/// <param name="Minutes">Minutes from the first set to the last.</param>
/// <param name="Exercises">The names of the exercises done, in the order they were started.</param>
/// <param name="Cardio">The day's cardio entries.</param>
public sealed record HistoryWorkoutDto(
    DateOnly Date,
    string Name,
    int Sets,
    decimal TotalWeightLb,
    int Minutes,
    IReadOnlyList<string> Exercises,
    IReadOnlyList<CardioEntryDto> Cardio);

/// <summary>Progress on one exercise (GET /api/history/exercises), most recently done first.</summary>
/// <param name="ExerciseId">The exercise in the library.</param>
/// <param name="Name">The exercise's name.</param>
/// <param name="BestWeightLb">The heaviest weight ever, in pounds; null when never done with a weight.</param>
/// <param name="TotalWeightLb">Reps × weight of every set, in pounds.</param>
/// <param name="TotalReps">Reps of every set.</param>
/// <param name="Workouts">How many days it was done on.</param>
/// <param name="AdjustedSets">Sets where the weight or reps were changed from the plan.</param>
/// <param name="Points">The latest days it was done on, oldest first.</param>
public sealed record ExerciseProgressDto(
    Guid ExerciseId,
    string Name,
    decimal? BestWeightLb,
    decimal TotalWeightLb,
    int TotalReps,
    int Workouts,
    int AdjustedSets,
    IReadOnlyList<ProgressPointDto> Points);

/// <summary>One day of one exercise.</summary>
/// <param name="Date">The day.</param>
/// <param name="BestWeightLb">That day's heaviest weight, in pounds; null for bodyweight.</param>
/// <param name="TotalWeightLb">Reps × weight that day, in pounds.</param>
/// <param name="Reps">Reps that day.</param>
public sealed record ProgressPointDto(DateOnly Date, decimal? BestWeightLb, decimal TotalWeightLb, int Reps);
