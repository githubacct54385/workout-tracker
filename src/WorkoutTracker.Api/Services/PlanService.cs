using WorkoutTracker.Api.Repositories;
using WorkoutTracker.Api.Services.Planning;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Services;

/// <summary>How a plan request ended.</summary>
public enum PlanOutcome
{
    Ok,

    /// <summary>The choices were not valid; see <see cref="PlanResult.Errors"/>.</summary>
    Invalid,

    /// <summary>The user already has a plan, so a first plan cannot be created.</summary>
    AlreadyHasPlan,

    /// <summary>The user has no plan to regenerate.</summary>
    NoPlan,
}

/// <summary>The result of creating or regenerating a plan.</summary>
public sealed record PlanResult(PlanOutcome Outcome, PlanDto? Plan, IReadOnlyList<string> Errors)
{
    public static PlanResult Ok(PlanDto plan) => new(PlanOutcome.Ok, plan, []);

    public static PlanResult Fail(PlanOutcome outcome, params string[] errors) => new(outcome, null, errors);
}

/// <summary>
/// Creates, regenerates and reads the signed-in user's plans, and nobody
/// else's. "Today" is the user's local date from <see cref="IUserClock"/>.
/// </summary>
/// <remarks>
/// When a regenerated plan starts:
/// <list type="bullet">
/// <item>No set logged today: the new plan starts today, and the old plan ends yesterday.</item>
/// <item>At least one set logged today: today stays on the old plan, which ends today, and the new plan starts tomorrow.</item>
/// </list>
/// Any plan that would still apply on or after the new start date ends the day
/// before it, so exactly one plan applies on each day. Plans, sessions and set
/// logs are never deleted. Edits to a plan (<see cref="PlanEditService"/>) are
/// not carried over to a regenerated one.
/// </remarks>
public sealed class PlanService(
    IWorkoutPlanRepository plans,
    IExerciseRepository exercises,
    IWorkoutLogRepository workoutLog,
    PlanGenerator generator,
    ICurrentUser currentUser,
    IUserClock clock,
    TimeProvider timeProvider)
{
    /// <summary>Creates the user's first plan, starting today.</summary>
    public async Task<PlanResult> CreateAsync(PlanChoicesRequest choices, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        if (await plans.HasOpenPlanAsync(userId, cancellationToken))
        {
            return PlanResult.Fail(
                PlanOutcome.AlreadyHasPlan,
                "You already have a plan. Regenerate it to get a new one.");
        }

        return await GenerateAndSaveAsync(userId, choices, clock.Today, cancellationToken);
    }

    /// <summary>Replaces the user's current plan; see the class remarks for when the new one starts.</summary>
    public async Task<PlanResult> RegenerateAsync(PlanChoicesRequest choices, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        if (!await plans.HasOpenPlanAsync(userId, cancellationToken))
        {
            return PlanResult.Fail(PlanOutcome.NoPlan, "You don't have a plan yet. Create one first.");
        }

        var today = clock.Today;
        var loggedToday = await workoutLog.HasLoggedSetOnAsync(userId, today, cancellationToken);
        var startsOn = loggedToday ? today.AddDays(1) : today;

        return await GenerateAndSaveAsync(userId, choices, startsOn, cancellationToken);
    }

    /// <summary>The plan that applies today, or null.</summary>
    public async Task<PlanDto?> GetCurrentAsync(CancellationToken cancellationToken)
    {
        var plan = await plans.GetForDateAsync(currentUser.Id, clock.Today, cancellationToken);
        return plan is null ? null : await ToDtoAsync(plan, cancellationToken);
    }

    /// <summary>A regenerated plan that starts after today, or null.</summary>
    public async Task<PlanDto?> GetNextAsync(CancellationToken cancellationToken)
    {
        var plan = await plans.GetStartingAfterAsync(currentUser.Id, clock.Today, cancellationToken);
        return plan is null ? null : await ToDtoAsync(plan, cancellationToken);
    }

    private async Task<PlanResult> GenerateAndSaveAsync(
        Guid userId, PlanChoicesRequest choices, DateOnly startsOn, CancellationToken cancellationToken)
    {
        if (choices.TrainingDays is null || choices.Equipment is null)
        {
            return PlanResult.Fail(PlanOutcome.Invalid, "Pick a focus, your training days and your equipment.");
        }

        // A different seed for each plan the user has had, so regenerating with
        // the same choices gives a different mix when the library allows.
        var seed = await plans.CountAsync(userId, cancellationToken);
        var library = await exercises.GetApprovedAsync(cancellationToken);
        var generated = generator.Generate(
            new PlanRequest(choices.Focus, choices.TrainingDays, choices.Equipment, seed, choices.MinutesPerWorkout),
            library);
        if (!generated.Succeeded)
        {
            return PlanResult.Fail(PlanOutcome.Invalid, [.. generated.Errors]);
        }

        var plan = generated.Plan!;
        plan.UserId = userId;
        plan.StartsOn = startsOn;
        plan.CreatedAt = timeProvider.GetUtcNow();

        var dayBefore = startsOn.AddDays(-1);
        foreach (var older in await plans.GetApplyingOnOrAfterForUpdateAsync(userId, startsOn, cancellationToken))
        {
            older.EndedOn = dayBefore;
        }

        await plans.AddAsync(plan, cancellationToken);
        return PlanResult.Ok(ToDto(plan, library));
    }

    private async Task<PlanDto> ToDtoAsync(WorkoutPlan plan, CancellationToken cancellationToken)
    {
        var ids = plan.Days.SelectMany(d => d.Exercises).Select(e => e.ExerciseId).Distinct().ToList();
        return ToDto(plan, await exercises.GetByIdsAsync(ids, cancellationToken));
    }

    internal static PlanDto ToDto(WorkoutPlan plan, IEnumerable<Exercise> library)
    {
        var byId = library.ToDictionary(e => e.Id);
        var range = PlanRules.RepRangeFor(plan.Focus);
        return new PlanDto(
            plan.Id,
            plan.Focus,
            plan.DaysPerWeek,
            plan.StartsOn,
            plan.EndedOn,
            [
                .. plan.Days
                    .OrderBy(d => PlanRules.MondayFirstIndex(d.DayOfWeek))
                    .Select(d => new PlanDayDto(
                        d.Id,
                        d.DayOfWeek,
                        d.Name,
                        [
                            .. d.Exercises.OrderBy(e => e.Order).Select(e =>
                            {
                                var exercise = byId.GetValueOrDefault(e.ExerciseId);
                                return new PlannedExerciseDto(
                                    e.Id,
                                    e.ExerciseId,
                                    exercise?.Name ?? "Unknown exercise",
                                    exercise?.MuscleGroup ?? default,
                                    [.. (exercise?.Equipment ?? []).Select(x => x.Equipment).Order()],
                                    e.Order,
                                    e.Sets,
                                    e.Reps,
                                    Math.Max(e.Reps, range.High),
                                    e.WeightLb);
                            }),
                        ],
                        WorkoutDuration.EstimateMinutes(plan.Focus, d.Exercises.Sum(e => e.Sets)))),
            ],
            plan.MinutesPerWorkout);
    }
}
