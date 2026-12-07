using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.IntegrationTests;

/// <summary>GET /api/history, /streak and /exercises (#23): only the signed-in user's own sets.</summary>
public class HistoryTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    [Fact]
    public async Task History_ListsMyWorkoutsNewestFirst_WithTotals_ExerciseProgressAndMyStreak()
    {
        var (client, userId) = await SignedInClientAsync();
        var plan = await CreatePlanAsync(client, PlanFocus.General, DaysFromToday(-2, 0));
        await StartPlanEarlierAsync(plan.Id, factory.Today.AddDays(-14));
        var exercise = plan.Days[0].Exercises.First(e => EquipmentNeeds.UsesWeight(e.Equipment));
        await LogSetsAsync(userId, factory.Today.AddDays(-2), Set(exercise, 10, 0, 25m), Set(exercise, 8, 10, 30m));
        await LogSetsAsync(userId, factory.Today, Set(exercise, 10, 0, 20m));
        var (other, otherId) = await SignedInClientAsync();
        await LogSetsAsync(otherId, factory.Today.AddDays(-1), Set(exercise, 10, 0, 200m));

        var history = await GetAsync<HistoryPageDto>(client, "/api/history");
        Assert.False(history.HasMore);
        Assert.Equal([factory.Today, factory.Today.AddDays(-2)], history.Workouts.Select(w => w.Date));
        var earlier = history.Workouts[1];
        Assert.Equal((2, 490m, 10), (earlier.Sets, earlier.TotalWeightLb, earlier.Minutes));
        Assert.Equal([exercise.Name], earlier.Exercises);

        var progress = Assert.Single(await GetAsync<List<ExerciseProgressDto>>(client, "/api/history/exercises"));
        Assert.Equal((30m, 690m, 28, 2), (progress.BestWeightLb!.Value, progress.TotalWeightLb, progress.TotalReps, progress.Workouts));
        Assert.Equal([30m, 20m], progress.Points.Select(p => p.BestWeightLb!.Value));

        // Yesterday was a rest day, so the run from two days ago holds.
        Assert.Equal(2, (await GetAsync<StreakDto>(client, "/api/history/streak")).Days);
        Assert.Single((await GetAsync<HistoryPageDto>(other, "/api/history")).Workouts);
    }

    [Fact]
    public async Task History_IsPaged_AndNeedsASignIn()
    {
        var (client, userId) = await SignedInClientAsync();
        var plan = await CreatePlanAsync(client, PlanFocus.General, DaysFromToday(0, 2));
        var exercise = plan.Days[0].Exercises[0];
        for (var day = 1; day <= 21; day++)
        {
            await LogSetsAsync(userId, factory.Today.AddDays(-day), Set(exercise, 10, 0));
        }

        var first = await GetAsync<HistoryPageDto>(client, "/api/history");
        var second = await GetAsync<HistoryPageDto>(client, "/api/history?page=2");

        Assert.Equal((20, true), (first.Workouts.Count, first.HasMore));
        Assert.Equal(factory.Today.AddDays(-21), Assert.Single(second.Workouts).Date);
        Assert.False(second.HasMore);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/history?page=0")).StatusCode);
        var anonymous = factory.CreateBrowserClientWithLocalDate();
        foreach (var url in new[] { "/api/history", "/api/history/streak", "/api/history/exercises" })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(url)).StatusCode);
        }
    }

    private static async Task<T> GetAsync<T>(HttpClient client, string url) =>
        (await client.GetFromJsonAsync<T>(url, ApiJson.Options))!;

    // Helpers

    private sealed record LoggedSet(Guid ExerciseId, Guid PlannedExerciseId, int Reps, decimal? WeightLb, double Minutes);

    /// <summary>A set of a planned exercise, logged <paramref name="minutes"/> after the first; 20 lb unless it lifts no weight.</summary>
    private static LoggedSet Set(PlannedExerciseDto exercise, int reps, double minutes, decimal? weightLb = null) =>
        new(exercise.ExerciseId, exercise.Id, reps, EquipmentNeeds.UsesWeight(exercise.Equipment) ? weightLb ?? 20m : null, minutes);

    private DayOfWeek[] DaysFromToday(params int[] offsets) =>
        [.. offsets.Select(o => factory.Today.AddDays(o).DayOfWeek)];

    private static async Task<PlanDto> CreatePlanAsync(HttpClient client, PlanFocus focus, DayOfWeek[] days)
    {
        var response = await client.PostAsJsonAsync("/api/plans", new PlanChoicesRequest(focus, days, [Equipment.Dumbbell]), ApiJson.Options);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PlanDto>(ApiJson.Options))!;
    }

    private async Task StartPlanEarlierAsync(Guid planId, DateOnly startsOn)
    {
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var plan = await db.WorkoutPlans.SingleAsync(p => p.Id == planId);
            plan.StartsOn = startsOn;
            await db.SaveChangesAsync();
        }
    }

    /// <summary>Inserts sets into the user's session on a date (creating it), numbered per exercise.</summary>
    private async Task LogSetsAsync(Guid userId, DateOnly date, params LoggedSet[] sets)
    {
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var start = factory.Clock.GetUtcNow();
            var session = await db.WorkoutSessions.SingleOrDefaultAsync(s => s.UserId == userId && s.Date == date);
            if (session is null)
            {
                session = new WorkoutSession { Id = Guid.NewGuid(), UserId = userId, Date = date, StartedAt = start };
                db.WorkoutSessions.Add(session);
            }

            var existing = await db.SetLogs.Where(l => l.WorkoutSessionId == session.Id).ToListAsync();
            foreach (var set in sets)
            {
                var at = start.AddMinutes(set.Minutes);
                var log = new SetLog
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    WorkoutSessionId = session.Id,
                    ExerciseId = set.ExerciseId,
                    PlannedExerciseId = set.PlannedExerciseId,
                    SetNumber = existing.Count(l => l.ExerciseId == set.ExerciseId) + 1,
                    Reps = set.Reps,
                    WeightLb = set.WeightLb,
                    CompletedAt = at,
                    UpdatedAt = at,
                };
                existing.Add(log);
                db.SetLogs.Add(log);
            }

            await db.SaveChangesAsync();
        }
    }

    private async Task<(HttpClient Client, Guid UserId)> SignedInClientAsync()
    {
        var client = factory.CreateBrowserClientWithLocalDate();
        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest { Email = $"user-{Guid.NewGuid():N}@example.test", Password = "correct horse battery" });
        response.EnsureSuccessStatusCode();
        var me = await client.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me");
        return (client, me!.Id);
    }
}
