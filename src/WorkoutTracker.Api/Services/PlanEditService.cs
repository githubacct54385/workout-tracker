using WorkoutTracker.Api.Repositories;
using WorkoutTracker.Api.Services.Planning;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Services;

/// <summary>
/// Adds, removes and replaces exercises on the signed-in user's plan.
/// </summary>
/// <remarks>
/// An edit never changes a saved plan: it saves an edited copy, the same way
/// regenerating saves a new plan. So earlier days still show the plan they had,
/// and logged sets keep pointing at the planned exercise they were for.
/// The copy starts today, or tomorrow when a set is already logged today.
/// Edits are made to the plan with no end date, and regenerating replaces them.
/// </remarks>
public sealed class PlanEditService(
    IWorkoutPlanRepository plans,
    IExerciseRepository exercises,
    IWorkoutLogRepository workoutLog,
    IExerciseSwapRepository swaps,
    ICurrentUser currentUser,
    IUserClock clock,
    TimeProvider timeProvider)
{
    /// <summary>What can be added to a day; null when the day isn't on the user's plan.</summary>
    public async Task<IReadOnlyList<AddableExerciseDto>?> GetAddableAsync(Guid planDayId, CancellationToken cancellationToken)
    {
        var plan = await plans.GetOpenAsync(currentUser.Id, cancellationToken);
        if (plan?.Days.FirstOrDefault(d => d.Id == planDayId) is not { } day)
        {
            return null;
        }

        var onDay = day.Exercises.Select(e => e.ExerciseId).ToHashSet();
        return
        [
            .. (await exercises.GetApprovedAsync(cancellationToken))
                .Where(e => e.Kind == ExerciseKind.Strength && !onDay.Contains(e.Id))
                .OrderBy(e => e.MuscleGroup)
                .ThenBy(e => e.Name, StringComparer.Ordinal)
                .Select(e => new AddableExerciseDto(
                    e.Id, e.Name, e.MuscleGroup, [.. e.Equipment.Select(x => x.Equipment).Order()])),
        ];
    }

    /// <summary>Adds an exercise to the end of a day, with the focus's usual sets and reps.</summary>
    public async Task<PlanResult> AddAsync(Guid planDayId, Guid exerciseId, CancellationToken cancellationToken)
    {
        var plan = await plans.GetOpenAsync(currentUser.Id, cancellationToken);
        var day = plan?.Days.FirstOrDefault(d => d.Id == planDayId);
        var addable = await GetAddableAsync(planDayId, cancellationToken);
        if (plan is null || day is null || addable?.Any(e => e.ExerciseId == exerciseId) != true)
        {
            return Changed();
        }

        if (day.Exercises.Count >= PlanRules.MaxExercisesPerDay)
        {
            return PlanResult.Fail(
                PlanOutcome.Invalid, $"A day can have up to {PlanRules.MaxExercisesPerDay} exercises. Remove one first.");
        }

        return await SaveCopyAsync(
            plan,
            copy => Day(copy, day).Exercises.Add(new PlannedExercise
            {
                ExerciseId = exerciseId,
                Order = day.Exercises.Max(e => e.Order) + 1,
                Sets = PlanRules.SetsFor(plan.Focus),
                Reps = PlanRules.RepRangeFor(plan.Focus).Low,
            }),
            null,
            cancellationToken);
    }

    /// <summary>Takes an exercise off its day. A day keeps at least one.</summary>
    public async Task<PlanResult> RemoveAsync(Guid plannedExerciseId, CancellationToken cancellationToken)
    {
        var plan = await plans.GetOpenAsync(currentUser.Id, cancellationToken);
        var day = plan?.Days.FirstOrDefault(d => d.Exercises.Any(e => e.Id == plannedExerciseId));
        if (plan is null || day is null)
        {
            return Changed();
        }

        if (day.Exercises.Count == 1)
        {
            return PlanResult.Fail(PlanOutcome.Invalid, "A training day needs at least one exercise. Add another first.");
        }

        return await SaveCopyAsync(
            plan,
            copy =>
            {
                var copied = Day(copy, day);
                var order = day.Exercises.Single(e => e.Id == plannedExerciseId).Order;
                copied.Exercises.RemoveAll(e => e.Order == order);
                var position = 1;
                foreach (var exercise in copied.Exercises.OrderBy(e => e.Order))
                {
                    exercise.Order = position++;
                }
            },
            null,
            cancellationToken);
    }

    /// <summary>
    /// Puts another exercise in a planned exercise's place, keeping its sets and
    /// reps. <paramref name="plan"/> must be the user's plan with no end date.
    /// </summary>
    public Task<PlanResult> ReplaceAsync(
        WorkoutPlan plan, Guid plannedExerciseId, Guid exerciseId, CancellationToken cancellationToken)
    {
        var day = plan.Days.Single(d => d.Exercises.Any(e => e.Id == plannedExerciseId));
        var order = day.Exercises.Single(e => e.Id == plannedExerciseId).Order;
        return SaveCopyAsync(
            plan,
            copy =>
            {
                var slot = Day(copy, day).Exercises.Single(e => e.Order == order);
                slot.ExerciseId = exerciseId;
                slot.WeightLb = null;
            },
            plannedExerciseId,
            cancellationToken);
    }

    private static PlanDay Day(WorkoutPlan copy, PlanDay original) =>
        copy.Days.Single(d => d.DayOfWeek == original.DayOfWeek);

    private static PlanResult Changed() =>
        PlanResult.Fail(PlanOutcome.NoPlan, "Your plan has changed. Reload and try again.");

    private async Task<PlanResult> SaveCopyAsync(
        WorkoutPlan plan, Action<WorkoutPlan> edit, Guid? replacedId, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var today = clock.Today;
        var startsOn = plan.StartsOn > today ? plan.StartsOn
            : await workoutLog.HasLoggedSetOnAsync(userId, today, cancellationToken) ? today.AddDays(1)
            : today;

        // Old ID to copy, to carry over swaps made for today.
        var copies = new Dictionary<Guid, PlannedExercise>();
        var copy = new WorkoutPlan
        {
            UserId = userId,
            Focus = plan.Focus,
            DaysPerWeek = plan.DaysPerWeek,
            MinutesPerWorkout = plan.MinutesPerWorkout,
            StartsOn = startsOn,
            CreatedAt = timeProvider.GetUtcNow(),
            Days =
            [
                .. plan.Days.Select(d => new PlanDay
                {
                    DayOfWeek = d.DayOfWeek,
                    Name = d.Name,
                    Exercises =
                    [
                        .. d.Exercises.Select(e => copies[e.Id] = new PlannedExercise
                        {
                            ExerciseId = e.ExerciseId,
                            Order = e.Order,
                            Sets = e.Sets,
                            Reps = e.Reps,
                            WeightLb = e.WeightLb,
                        }),
                    ],
                }),
            ],
        };
        edit(copy);

        foreach (var older in await plans.GetApplyingOnOrAfterForUpdateAsync(userId, startsOn, cancellationToken))
        {
            older.EndedOn = startsOn.AddDays(-1);
        }

        await plans.AddAsync(copy, cancellationToken);

        if (startsOn == today)
        {
            var kept = copy.Days.SelectMany(d => d.Exercises).ToHashSet();
            foreach (var (oldId, exerciseId) in await swaps.GetOnAsync(userId, today, cancellationToken))
            {
                if (oldId != replacedId && copies.TryGetValue(oldId, out var now) && kept.Contains(now))
                {
                    await swaps.SetAsync(userId, today, now.Id, exerciseId, cancellationToken);
                }
            }
        }

        var ids = copy.Days.SelectMany(d => d.Exercises).Select(e => e.ExerciseId).Distinct().ToList();
        return PlanResult.Ok(PlanService.ToDto(copy, await exercises.GetByIdsAsync(ids, cancellationToken)));
    }
}
