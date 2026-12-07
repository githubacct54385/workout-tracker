using WorkoutTracker.Api.Repositories;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Api.Services;

/// <summary>
/// The signed-in user's streak, past workouts and per-exercise progress, all
/// worked out from their own logged sets and cardio; nothing extra is stored.
/// </summary>
public sealed class HistoryService(
    IWorkoutPlanRepository plans,
    IExerciseRepository exercises,
    IWorkoutLogRepository workoutLog,
    ICardioRepository cardio,
    ICurrentUser currentUser,
    IUserClock clock)
{
    /// <summary>Workouts on one page of the history.</summary>
    public const int PageSize = 20;

    /// <summary>The most days shown in an exercise's progress.</summary>
    public const int ProgressPoints = 12;

    public async Task<StreakDto> GetStreakAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var today = clock.Today;
        var active = (await workoutLog.GetDatesWithSetsAsync(userId, DateOnly.MinValue, today, cancellationToken)).ToHashSet();
        active.UnionWith((await cardio.GetBetweenAsync(userId, DateOnly.MinValue, today, cancellationToken)).Select(c => c.Date));
        if (active.Count == 0)
        {
            return new StreakDto(0);
        }

        var applying = await plans.GetApplyingBetweenAsync(userId, active.Min(), today, cancellationToken);
        return new StreakDto(StreakRules.Count(today, active, date => PlanCalendar.TrainingDayOn(applying, date) is not null));
    }

    /// <summary>A page of days with sets or cardio, newest first, today included.</summary>
    public async Task<HistoryPageDto> GetPageAsync(int page, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var entries = await cardio.GetBetweenAsync(userId, DateOnly.MinValue, clock.Today, cancellationToken);
        var dates = (await workoutLog.GetDatesWithSetsAsync(userId, DateOnly.MinValue, clock.Today, cancellationToken))
            .Union(entries.Select(c => c.Date))
            .OrderDescending()
            .ToList();
        var skip = (long)(page - 1) * PageSize;
        var shown = skip >= dates.Count ? [] : dates.Skip((int)skip).Take(PageSize).ToList();
        if (shown.Count == 0)
        {
            return new HistoryPageDto(page, false, []);
        }

        var sets = await workoutLog.GetSetsBetweenAsync(userId, shown[^1], shown[0], cancellationToken);
        var applying = await plans.GetApplyingBetweenAsync(userId, shown[^1], shown[0], cancellationToken);
        var names = await NamesAsync(sets, cancellationToken);
        var byDate = sets.ToLookup(s => s.Date, s => s.Set);
        var cardioByDate = entries.ToLookup(c => c.Date);

        return new HistoryPageDto(
            page,
            skip + shown.Count < dates.Count,
            [
                .. shown.Select(date =>
                {
                    var day = byDate[date].ToList();
                    return new HistoryWorkoutDto(
                        date,
                        day.Count == 0 ? TodayService.CardioName
                            : PlanCalendar.TrainingDayOn(applying, date)?.Day.Name ?? TodayService.UnplannedWorkoutName,
                        day.Count,
                        WorkoutProgressRules.TotalWeightLb(day),
                        WorkoutProgressRules.Minutes(day),
                        [
                            .. day.GroupBy(s => s.ExerciseId)
                                .OrderBy(g => g.Min(s => s.CompletedAt))
                                .Select(g => names.GetValueOrDefault(g.Key, "Unknown exercise")),
                        ],
                        [.. cardioByDate[date].Select(CardioService.ToDto)]);
                }),
            ]);
    }

    /// <summary>Progress on every exercise the user has done, most recently done first.</summary>
    public async Task<IReadOnlyList<ExerciseProgressDto>> GetExercisesAsync(CancellationToken cancellationToken)
    {
        var sets = await workoutLog.GetSetsBetweenAsync(currentUser.Id, DateOnly.MinValue, clock.Today, cancellationToken);
        var names = await NamesAsync(sets, cancellationToken);
        return
        [
            .. sets.GroupBy(s => s.Set.ExerciseId)
                .Select(g =>
                {
                    var days = g.GroupBy(s => s.Date, s => s.Set)
                        .OrderBy(d => d.Key)
                        .Select(d => new ProgressPointDto(
                            d.Key,
                            d.Max(s => s.WeightLb),
                            WorkoutProgressRules.TotalWeightLb(d),
                            d.Sum(s => s.Reps)))
                        .ToList();
                    return new ExerciseProgressDto(
                        g.Key,
                        names.GetValueOrDefault(g.Key, "Unknown exercise"),
                        days.Max(d => d.BestWeightLb),
                        days.Sum(d => d.TotalWeightLb),
                        days.Sum(d => d.Reps),
                        days.Count,
                        g.Count(s => s.Set.WasAdjusted),
                        [.. days.TakeLast(ProgressPoints)]);
                })
                .OrderByDescending(e => e.Points[^1].Date)
                .ThenBy(e => e.Name, StringComparer.Ordinal),
        ];
    }

    private async Task<Dictionary<Guid, string>> NamesAsync(List<SetOnDate> sets, CancellationToken cancellationToken) =>
        (await exercises.GetByIdsAsync([.. sets.Select(s => s.Set.ExerciseId).Distinct()], cancellationToken))
            .ToDictionary(e => e.Id, e => e.Name);
}
