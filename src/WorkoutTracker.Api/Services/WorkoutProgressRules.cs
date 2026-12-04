using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Services;

/// <summary>
/// The fixed rules for the Today page (#49): when an exercise and the day are
/// done, the week strip, and the "Workout complete" stats. Everything is
/// worked out from the user's logged sets; nothing extra is stored.
/// </summary>
public static class WorkoutProgressRules
{
    /// <summary>An exercise is done when the sets logged today reach its planned sets.</summary>
    public static bool IsExerciseDone(int loggedSets, int plannedSets) =>
        plannedSets > 0 && loggedSets >= plannedSets;

    /// <summary>The day is complete when it has exercises and every one of them is done.</summary>
    public static bool IsDayComplete(IReadOnlyCollection<(int LoggedSets, int PlannedSets)> exercises)
    {
        ArgumentNullException.ThrowIfNull(exercises);
        return exercises.Count > 0 && exercises.All(e => IsExerciseDone(e.LoggedSets, e.PlannedSets));
    }

    /// <summary>Total weight lifted, in pounds: reps × weight of every set. Bodyweight sets count 0.</summary>
    public static decimal TotalWeightLb(IEnumerable<SetLog> sets)
    {
        ArgumentNullException.ThrowIfNull(sets);
        return sets.Sum(s => s.Reps * (s.WeightLb ?? 0m));
    }

    /// <summary>Minutes from the first set to the last, rounded to the nearest minute; 0 with fewer than two sets.</summary>
    public static int Minutes(IReadOnlyCollection<SetLog> sets)
    {
        ArgumentNullException.ThrowIfNull(sets);
        if (sets.Count == 0)
        {
            return 0;
        }

        var span = sets.Max(s => s.CompletedAt) - sets.Min(s => s.CompletedAt);
        return (int)Math.Round(span.TotalMinutes, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// The exercises where today's heaviest weight beats the heaviest weight of
    /// every earlier workout. An exercise never done with a weight before is
    /// not a personal best (there is nothing to beat).
    /// </summary>
    /// <param name="todaysSets">Today's sets, any exercise.</param>
    /// <param name="heaviestBefore">The heaviest weight in pounds before today, by exercise ID.</param>
    /// <param name="names">Exercise names by ID.</param>
    public static IReadOnlyList<PersonalBestDto> PersonalBests(
        IEnumerable<SetLog> todaysSets,
        IReadOnlyDictionary<Guid, decimal> heaviestBefore,
        IReadOnlyDictionary<Guid, string> names)
    {
        ArgumentNullException.ThrowIfNull(todaysSets);
        ArgumentNullException.ThrowIfNull(heaviestBefore);
        ArgumentNullException.ThrowIfNull(names);
        return
        [
            .. todaysSets
                .Where(s => s.WeightLb is not null)
                .GroupBy(s => s.ExerciseId)
                .Select(g => (ExerciseId: g.Key, Heaviest: g.Max(s => s.WeightLb!.Value)))
                .Where(x => heaviestBefore.TryGetValue(x.ExerciseId, out var before) && x.Heaviest > before)
                .Select(x => new PersonalBestDto(
                    x.ExerciseId,
                    names.GetValueOrDefault(x.ExerciseId, "Unknown exercise"),
                    x.Heaviest,
                    heaviestBefore[x.ExerciseId])),
        ];
    }

    /// <summary>How a day of the week strip shows, compared with today.</summary>
    /// <param name="date">The day.</param>
    /// <param name="today">The user's today.</param>
    /// <param name="isTrainingDay">True when the plan that applies that day trains on it.</param>
    /// <param name="hasSets">True when the user logged a set that day.</param>
    public static WeekDayStatus WeekStatus(DateOnly date, DateOnly today, bool isTrainingDay, bool hasSets) =>
        date == today ? WeekDayStatus.Today
            : date < today ? (hasSets ? WeekDayStatus.Done : isTrainingDay ? WeekDayStatus.Missed : WeekDayStatus.Rest)
            : isTrainingDay ? WeekDayStatus.Upcoming
            : WeekDayStatus.Rest;

    /// <summary>The Monday of the week a date falls in.</summary>
    public static DateOnly WeekStart(DateOnly date) =>
        date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
}
