using WorkoutTracker.Api.Repositories;
using WorkoutTracker.Api.Services.Planning;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Services;

/// <summary>The answer to a preview request: whether the date can be previewed, and the day (null on a rest day).</summary>
public sealed record PreviewResult(bool InRange, DayPreviewDto? Day);

/// <summary>The answer to a past-day request: whether the date is before today, and the day.</summary>
public sealed record PastDayResult(bool InRange, PastDayDto? Day);

/// <summary>
/// Builds the signed-in user's workout for today (their local date from
/// <see cref="IUserClock"/>), reading only their own plans and sets.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>The plan is the one that applies today (<c>StartsOn</c> on or before
/// today, and no <c>EndedOn</c> or one on or after today). So after a plan is
/// regenerated with a set already logged today, today keeps the old plan and
/// tomorrow shows the new one.</item>
/// <item>A weekday with no plan day is a rest day; it names the next training
/// day within a week, following a regenerated plan that starts later.</item>
/// <item>Every day also carries the week strip (Monday to Sunday), the next
/// training day after today ("up next") and, once every planned set is
/// logged, the "Workout complete" stats (<see cref="WorkoutProgressRules"/>).</item>
/// <item>A logged set belongs to the planned exercise it points to. A set
/// that points to none (or to an exercise not on today's plan day) goes to
/// the first exercise on the day with the same library exercise.</item>
/// <item>"Sets done" counts at most the planned sets of each exercise, so an
/// extra set never shows more than the total.</item>
/// <item>An earlier day shows what was logged that day, read-only, with the
/// same stats as the "Workout complete" screen.</item>
/// <item>A rest day carries what was logged in the last few days, for the
/// muscle map.</item>
/// <item>Before the first set of an exercise today, it gets a weight
/// suggestion when last time hit every rep, or is marked "missed reps" when it
/// didn't (<see cref="WeightSuggestionRules"/>). After a set is logged neither
/// shows, so the user is asked at most once per workout.</item>
/// </list>
/// </remarks>
public sealed class TodayService(
    IWorkoutPlanRepository plans,
    IExerciseRepository exercises,
    IWorkoutLogRepository workoutLog,
    ICardioRepository cardio,
    IExerciseSwapRepository swaps,
    IUserSettingsRepository settings,
    ICurrentUser currentUser,
    IUserClock clock)
{
    /// <summary>The name a rest day is shown with.</summary>
    public const string RestDayName = "Rest day";

    /// <summary>The name of an earlier day with sets logged but no training planned.</summary>
    public const string UnplannedWorkoutName = "Workout";

    /// <summary>The name of an earlier day with cardio but no sets.</summary>
    public const string CardioName = "Cardio";

    /// <summary>How many days ahead a rest day looks for the next training day.</summary>
    public const int LookAheadDays = 7;

    /// <summary>How many days back a rest day's muscle map looks.</summary>
    public const int RecentDays = 3;

    /// <summary>Today's workout, or null when no plan applies today.</summary>
    public async Task<TodayDto?> GetAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var today = clock.Today;
        var weekStart = WorkoutProgressRules.WeekStart(today);

        // Every plan that applies from Monday of this week to a week from today:
        // enough for today, the week strip and the next training day.
        var applying = await plans.GetApplyingBetweenAsync(userId, weekStart, today.AddDays(LookAheadDays), cancellationToken);
        var plan = PlanCalendar.PlanOn(applying, today);
        if (plan is null)
        {
            return null;
        }

        var week = await WeekAsync(userId, today, weekStart, applying, cancellationToken);
        var upNext = PlanCalendar.NextTrainingDay(applying, today, LookAheadDays) is { } next
            ? await PreviewAsync(userId, next, cancellationToken)
            : null;

        var day = PlanCalendar.TrainingDayOn(applying, today);
        return day is null
            ? new TodayDto(
                today,
                true,
                RestDayName,
                null,
                0,
                0,
                0,
                0,
                [],
                upNext is null ? null : new NextTrainingDayDto(upNext.Date, upNext.Name),
                false,
                week,
                upNext,
                null,
                await RecentWorkAsync(userId, today, cancellationToken))
            : await TrainingDayAsync(userId, today, day.Plan, day.Day, week, upNext, cancellationToken);
    }

    /// <summary>
    /// A coming-up training day, read-only: from tomorrow to
    /// <see cref="LookAheadDays"/> days ahead.
    /// </summary>
    public async Task<PreviewResult> GetPreviewAsync(DateOnly date, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var today = clock.Today;
        if (date <= today || date > today.AddDays(LookAheadDays))
        {
            return new PreviewResult(false, null);
        }

        var plansThatDay = await plans.GetApplyingBetweenAsync(userId, date, date, cancellationToken);
        return PlanCalendar.TrainingDayOn(plansThatDay, date) is { } day
            ? new PreviewResult(true, await PreviewAsync(userId, day, cancellationToken))
            : new PreviewResult(true, null);
    }

    /// <summary>
    /// An earlier day, read-only: the sets the user logged that day, by
    /// exercise, with that day's stats. Any date before today.
    /// </summary>
    public async Task<PastDayResult> GetPastDayAsync(DateOnly date, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        if (date >= clock.Today)
        {
            return new PastDayResult(false, null);
        }

        var plansThatDay = await plans.GetApplyingBetweenAsync(userId, date, date, cancellationToken);
        var planned = PlanCalendar.TrainingDayOn(plansThatDay, date);
        var plannedOrder = (planned?.Day.Exercises ?? [])
            .OrderBy(e => e.Order)
            .Select(e => e.ExerciseId)
            .Distinct()
            .ToList();
        var setsPlanned = planned?.Day.Exercises.Sum(e => e.Sets) ?? 0;

        var sets = await workoutLog.GetSetsOnAsync(userId, date, cancellationToken);
        if (sets.Count == 0)
        {
            if ((await cardio.GetBetweenAsync(userId, date, date, cancellationToken)).Count > 0)
            {
                return new PastDayResult(true, new PastDayDto(date, WeekDayStatus.Done, CardioName, setsPlanned, [], null));
            }

            return new PastDayResult(true, new PastDayDto(
                date,
                planned is null ? WeekDayStatus.Rest : WeekDayStatus.Missed,
                planned?.Day.Name ?? RestDayName,
                setsPlanned,
                [],
                null));
        }

        var byExercise = sets
            .GroupBy(s => s.ExerciseId)
            .OrderBy(g => plannedOrder.IndexOf(g.Key) is var i and >= 0 ? i : int.MaxValue)
            .ThenBy(g => g.Min(s => s.CompletedAt))
            .ToList();
        var library = (await exercises.GetByIdsAsync([.. byExercise.Select(g => g.Key)], cancellationToken))
            .ToDictionary(e => e.Id);
        var stats = await FinishAsync(userId, date, sets, library, cancellationToken);
        var bests = stats.PersonalBests.Select(b => b.ExerciseId).ToHashSet();

        return new PastDayResult(true, new PastDayDto(
            date,
            WeekDayStatus.Done,
            planned?.Day.Name ?? UnplannedWorkoutName,
            setsPlanned,
            [
                .. byExercise.Select(g =>
                {
                    var exercise = library.GetValueOrDefault(g.Key);
                    return new PastExerciseDto(
                        g.Key,
                        exercise?.Name ?? "Unknown exercise",
                        [.. (exercise?.Equipment ?? []).Select(x => x.Equipment).Order()],
                        [.. g.OrderBy(s => s.SetNumber).Select(ToDto)],
                        bests.Contains(g.Key),
                        exercise?.MuscleGroup ?? default,
                        Helpers(exercise));
                }),
            ],
            stats));
    }

    private async Task<IReadOnlyList<WeekDayDto>> WeekAsync(
        Guid userId, DateOnly today, DateOnly weekStart, List<WorkoutPlan> applying, CancellationToken cancellationToken)
    {
        var withSets = weekStart < today
            ? (await workoutLog.GetDatesWithSetsAsync(userId, weekStart, today.AddDays(-1), cancellationToken)).ToHashSet()
            : [];
        if (weekStart < today)
        {
            withSets.UnionWith((await cardio.GetBetweenAsync(userId, weekStart, today.AddDays(-1), cancellationToken)).Select(c => c.Date));
        }

        return
        [
            .. Enumerable.Range(0, 7).Select(offset =>
            {
                var date = weekStart.AddDays(offset);
                var day = PlanCalendar.TrainingDayOn(applying, date);
                return new WeekDayDto(
                    date,
                    WorkoutProgressRules.WeekStatus(date, today, day is not null, withSets.Contains(date)),
                    day?.Day.Name);
            }),
        ];
    }

    private async Task<DayPreviewDto> PreviewAsync(Guid userId, PlanDayOn day, CancellationToken cancellationToken)
    {
        var planned = day.Day.Exercises.OrderBy(e => e.Order).ToList();
        var exerciseIds = planned.Select(e => e.ExerciseId).Distinct().ToList();
        var library = (await exercises.GetByIdsAsync(exerciseIds, cancellationToken)).ToDictionary(e => e.Id);
        var lastTime = (await workoutLog.GetRecentAsync(userId, exerciseIds, day.Date, 1, cancellationToken))
            .ToDictionary(p => p.ExerciseId);

        var items = planned.Select(e =>
        {
            var exercise = library.GetValueOrDefault(e.ExerciseId);
            var equipment = (exercise?.Equipment ?? []).Select(x => x.Equipment).Order().ToList();
            var weightLb = !EquipmentNeeds.UsesWeight(equipment) ? null
                : e.WeightLb ?? (lastTime.GetValueOrDefault(e.ExerciseId) is { } past
                    ? WeightSuggestionRules.WorkingWeightLb([.. past.Sets])
                    : null);
            return new PreviewExerciseDto(
                exercise?.Name ?? "Unknown exercise",
                equipment,
                e.Sets,
                e.Reps,
                SetRules.PrescribedReps(day.Plan.Focus, e.Reps),
                weightLb,
                exercise?.MuscleGroup ?? default,
                Helpers(exercise));
        }).ToList();

        var setsTotal = items.Sum(e => e.Sets);
        return new DayPreviewDto(
            day.Date,
            day.Day.Name,
            items.Count,
            setsTotal,
            WorkoutDuration.EstimateMinutes(day.Plan.Focus, setsTotal),
            items);
    }

    private async Task<TodayDto> TrainingDayAsync(
        Guid userId,
        DateOnly today,
        WorkoutPlan plan,
        PlanDay day,
        IReadOnlyList<WeekDayDto> week,
        DayPreviewDto? upNext,
        CancellationToken cancellationToken)
    {
        var planned = day.Exercises.OrderBy(e => e.Order).ToList();

        var original = planned.ToDictionary(e => e.Id, e => (e.ExerciseId, e.WeightLb));

        // An exercise swapped for today stands in for the planned one, without its weight.
        var swapped = await swaps.GetOnAsync(userId, today, cancellationToken);
        foreach (var e in planned)
        {
            if (swapped.TryGetValue(e.Id, out var replacement))
            {
                e.ExerciseId = replacement;
                e.WeightLb = null;
            }
        }

        var exerciseIds = planned.Select(e => e.ExerciseId).Distinct().ToList();
        var loggedToday = await workoutLog.GetSetsOnAsync(userId, today, cancellationToken);
        var library = (await exercises.GetByIdsAsync(
                [.. exerciseIds.Union(loggedToday.Select(s => s.ExerciseId))], cancellationToken))
            .ToDictionary(e => e.Id);
        var history = (await workoutLog.GetRecentAsync(
                userId, exerciseIds, today, WeightSuggestionRules.SessionsNeeded, cancellationToken))
            .GroupBy(p => p.ExerciseId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(p => p.Date).ToList());
        var unit = (await settings.GetAsync(userId, cancellationToken))?.WeightUnit ?? WeightUnit.Lb;

        var setsByPlannedExercise = AssignLoggedSets(planned, loggedToday);
        var swapsFor = await SwapOptionsAsync(userId, today, planned, original, cancellationToken);

        var dtos = planned.Select(e =>
        {
            var exercise = library.GetValueOrDefault(e.ExerciseId);
            var sessions = history.GetValueOrDefault(e.ExerciseId) ?? [];
            var past = sessions.FirstOrDefault();
            var equipment = (exercise?.Equipment ?? []).Select(x => x.Equipment).Order().ToList();
            var mainMuscle = exercise?.MuscleGroup ?? default;
            var targetReps = SetRules.PrescribedReps(plan.Focus, e.Reps);
            var loggedSets = setsByPlannedExercise[e.Id].Where(s => s.ExerciseId == e.ExerciseId).ToList();

            // Sets done before a swap count toward the target, so fewer are left.
            var earlier = setsByPlannedExercise[e.Id].Where(s => s.ExerciseId != e.ExerciseId).ToList();
            var earlierSets = Math.Min(earlier.Count, e.Sets);
            var setsLeft = e.Sets - earlierSets;
            var before = loggedSets.Count == 0 && past is not null;
            var suggestion = before
                ? WeightSuggestionRules.Suggest(
                    [.. sessions.Select(p => (IReadOnlyCollection<SetLog>)p.Sets)], setsLeft, targetReps, equipment, mainMuscle, unit)
                : null;
            var weightLb = e.WeightLb
                ?? (past is null || !EquipmentNeeds.UsesWeight(equipment) ? null : WeightSuggestionRules.WorkingWeightLb([.. past.Sets]));
            return new TodayExerciseDto(
                e.Id,
                e.ExerciseId,
                exercise?.Name ?? "Unknown exercise",
                equipment,
                mainMuscle,
                Helpers(exercise),
                e.Order,
                setsLeft,
                e.Reps,
                targetReps,
                weightLb,
                past is null ? null : new LastTimeDto(past.Date, [.. past.Sets.Select(ToDto)]),
                [.. loggedSets.Select(ToDto)],
                suggestion,
                before && !WeightSuggestionRules.HitEveryRep([.. past!.Sets], e.Sets, targetReps),
                WorkoutProgressRules.IsExerciseDone(loggedSets.Count, setsLeft),
                earlierSets,
                earlier.Count == 0
                    ? null
                    : string.Join(", ", earlier.Select(s => library.GetValueOrDefault(s.ExerciseId)?.Name).Distinct()),
                swapsFor[e.Id]);
        }).ToList();

        var setsTotal = dtos.Sum(e => e.Sets + e.EarlierSets);
        var setsDone = dtos.Sum(e => Math.Min(e.LoggedSets.Count, e.Sets) + e.EarlierSets);
        var isComplete = WorkoutProgressRules.IsDayComplete([.. dtos.Select(e => (e.LoggedSets.Count, e.Sets))]);
        var finish = isComplete
            ? await FinishAsync(userId, today, [.. setsByPlannedExercise.Values.SelectMany(s => s)], library, cancellationToken)
            : null;

        return new TodayDto(
            today,
            false,
            day.Name,
            Summary(day.Name, dtos),
            dtos.Count,
            setsTotal,
            setsDone,
            WorkoutDuration.EstimateMinutes(plan.Focus, setsTotal),
            dtos,
            null,
            isComplete,
            week,
            upNext,
            finish,
            []);
    }

    /// <summary>
    /// What can take each exercise's place today (<see cref="SwapService.CanReplace"/>), with
    /// what is needed to show it without a connection.
    /// </summary>
    private async Task<Dictionary<Guid, List<SwapOptionDto>>> SwapOptionsAsync(
        Guid userId,
        DateOnly today,
        List<PlannedExercise> planned,
        Dictionary<Guid, (Guid ExerciseId, decimal? WeightLb)> original,
        CancellationToken cancellationToken)
    {
        var onToday = planned.Select(e => e.ExerciseId).ToHashSet();
        var originals = (await exercises.GetByIdsAsync([.. original.Values.Select(o => o.ExerciseId).Distinct()], cancellationToken))
            .ToDictionary(e => e.Id);
        var approved = await exercises.GetApprovedAsync(cancellationToken);
        var choices = planned.ToDictionary(
            e => e.Id,
            e => originals.TryGetValue(original[e.Id].ExerciseId, out var was)
                ? approved.Where(c => SwapService.CanReplace(was, c) && !onToday.Contains(c.Id))
                    .OrderByDescending(c => c.Id == was.Id)
                    .ToList()
                : []);
        var lastTime = (await workoutLog.GetRecentAsync(
                userId, [.. choices.Values.SelectMany(c => c).Select(c => c.Id).Distinct()], today, 1, cancellationToken))
            .ToDictionary(p => p.ExerciseId);

        return choices.ToDictionary(
            slot => slot.Key,
            slot => slot.Value.Select(c =>
            {
                var equipment = c.Equipment.Select(x => x.Equipment).Order().ToList();
                var isPlanned = c.Id == original[slot.Key].ExerciseId;
                var past = lastTime.GetValueOrDefault(c.Id);
                var weightLb = (isPlanned ? original[slot.Key].WeightLb : null)
                    ?? (past is null || !EquipmentNeeds.UsesWeight(equipment) ? null : WeightSuggestionRules.WorkingWeightLb([.. past.Sets]));
                return new SwapOptionDto(
                    c.Id,
                    c.Name,
                    equipment,
                    isPlanned,
                    Helpers(c),
                    weightLb,
                    past is null ? null : new LastTimeDto(past.Date, [.. past.Sets.Select(ToDto)]));
            }).ToList());
    }

    /// <summary>What was logged in the days before today, by day and exercise.</summary>
    private async Task<IReadOnlyList<RecentWorkDto>> RecentWorkAsync(Guid userId, DateOnly today, CancellationToken cancellationToken)
    {
        var sets = await workoutLog.GetSetsBetweenAsync(userId, today.AddDays(-RecentDays), today.AddDays(-1), cancellationToken);
        var library = (await exercises.GetByIdsAsync([.. sets.Select(s => s.Set.ExerciseId).Distinct()], cancellationToken))
            .ToDictionary(e => e.Id);
        return
        [
            .. sets.GroupBy(s => (s.Date, s.Set.ExerciseId))
                .Where(g => library.ContainsKey(g.Key.ExerciseId))
                .Select(g =>
                {
                    var exercise = library[g.Key.ExerciseId];
                    return new RecentWorkDto(g.Key.Date, exercise.Name, exercise.MuscleGroup, Helpers(exercise), g.Count());
                })
                .OrderBy(w => w.Date)
                .ThenBy(w => w.Name, StringComparer.Ordinal),
        ];
    }

    private static List<MuscleGroup> Helpers(Exercise? exercise) =>
        [.. (exercise?.HelperMuscles ?? []).Select(h => h.MuscleGroup).Order()];

    /// <summary>The "Workout complete" stats, from a day's sets (today's, or an earlier day's).</summary>
    private async Task<FinishStatsDto> FinishAsync(
        Guid userId,
        DateOnly today,
        List<SetLog> sets,
        Dictionary<Guid, Exercise> library,
        CancellationToken cancellationToken)
    {
        var exerciseIds = sets.Select(s => s.ExerciseId).Distinct().ToList();
        var heaviestBefore = await workoutLog.GetHeaviestBeforeAsync(userId, exerciseIds, today, cancellationToken);
        return new FinishStatsDto(
            sets.Count,
            WorkoutProgressRules.TotalWeightLb(sets),
            WorkoutProgressRules.Minutes(sets),
            WorkoutProgressRules.PersonalBests(sets, heaviestBefore, library.ToDictionary(e => e.Key, e => e.Value.Name)));
    }

    /// <summary>"Full body day: quads, chest, lats": the day's main muscles in exercise order.</summary>
    private static string Summary(string dayName, IEnumerable<TodayExerciseDto> exercises) =>
        $"{dayName} day: {string.Join(", ", exercises.Select(e => e.MainMuscle).Distinct().Select(DisplayNames.Muscle))}";

    private static Dictionary<Guid, List<SetLog>> AssignLoggedSets(List<PlannedExercise> planned, List<SetLog> logged)
    {
        var byPlanned = planned.ToDictionary(e => e.Id, _ => new List<SetLog>());
        foreach (var set in logged)
        {
            var owner = set.PlannedExerciseId is { } id && byPlanned.ContainsKey(id)
                ? id
                : planned.FirstOrDefault(e => e.ExerciseId == set.ExerciseId)?.Id;
            if (owner is { } ownerId)
            {
                byPlanned[ownerId].Add(set);
            }
        }

        foreach (var sets in byPlanned.Values)
        {
            sets.Sort((a, b) => a.SetNumber.CompareTo(b.SetNumber));
        }

        return byPlanned;
    }

    private static LoggedSetDto ToDto(SetLog set) => new(set.Id, set.SetNumber, set.Reps, set.WeightLb);
}
