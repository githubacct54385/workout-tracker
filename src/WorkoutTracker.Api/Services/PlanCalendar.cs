using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Services;

/// <summary>A plan day on a date, with the plan it belongs to.</summary>
public sealed record PlanDayOn(DateOnly Date, WorkoutPlan Plan, PlanDay Day);

/// <summary>
/// Works out which plan day falls on a date, from a user's plans. The plan
/// that applies is the one that has started by then and not ended (the latest
/// start wins, then the newest), the same rule as GET /api/today.
/// </summary>
public static class PlanCalendar
{
    /// <summary>The plan that applies on a date; null when none does.</summary>
    public static WorkoutPlan? PlanOn(IEnumerable<WorkoutPlan> plans, DateOnly date)
    {
        ArgumentNullException.ThrowIfNull(plans);
        return plans
            .Where(p => p.StartsOn <= date && (p.EndedOn is null || p.EndedOn >= date))
            .OrderByDescending(p => p.StartsOn)
            .ThenByDescending(p => p.CreatedAt)
            .FirstOrDefault();
    }

    /// <summary>The training day on a date; null on a rest day or with no plan.</summary>
    public static PlanDayOn? TrainingDayOn(IEnumerable<WorkoutPlan> plans, DateOnly date)
    {
        var plan = PlanOn(plans, date);
        var day = plan?.Days.FirstOrDefault(d => d.DayOfWeek == date.DayOfWeek && d.Exercises.Count > 0);
        return day is null ? null : new PlanDayOn(date, plan!, day);
    }

    /// <summary>The first training day after a date, looking at most <paramref name="days"/> days ahead.</summary>
    public static PlanDayOn? NextTrainingDay(IReadOnlyCollection<WorkoutPlan> plans, DateOnly after, int days)
    {
        for (var offset = 1; offset <= days; offset++)
        {
            if (TrainingDayOn(plans, after.AddDays(offset)) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
