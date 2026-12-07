using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;
using WorkoutTracker.Shared.Time;

namespace WorkoutTracker.IntegrationTests;

/// <summary>
/// Today's workout, GET /api/today (issue #19). Sets for today are logged
/// through the set API (#20). Sets on earlier days, and sets with no planned
/// exercise, can't be logged through the API, so those are inserted straight
/// into the database. Every test signs up new users and picks training days
/// relative to <see cref="TestAppFactory.Today"/>, so tests can share the factory's clock.
/// </summary>
public class TodayTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    [Fact]
    public async Task TrainingDay_ShowsTheDaysExercisesInOrder_WithTotalsAndNoWeights()
    {
        var (client, _) = await SignedInClientAsync();
        var plan = await CreatePlanAsync(client, PlanFocus.Muscle, DaysFromToday(0, 2, 4));
        var planDay = plan.Days.Single(d => d.DayOfWeek == factory.Today.DayOfWeek);

        var today = await GetTodayAsync(client);

        Assert.Equal(factory.Today, today.Date);
        Assert.False(today.IsRestDay);
        Assert.Null(today.NextTrainingDay);
        Assert.Equal("Full body", today.Name);
        Assert.StartsWith("Full body day: ", today.Summary, StringComparison.Ordinal);
        Assert.Contains("quads", today.Summary, StringComparison.Ordinal);
        Assert.Equal(5, today.ExerciseCount);
        Assert.Equal(20, today.SetsTotal);
        Assert.Equal(0, today.SetsDone);
        Assert.Equal(45, today.EstimatedMinutes);

        Assert.Equal(planDay.Exercises.Select(e => e.Id), today.Exercises.Select(e => e.PlannedExerciseId));
        Assert.Equal([1, 2, 3, 4, 5], today.Exercises.Select(e => e.Order));
        Assert.All(today.Exercises, e =>
        {
            Assert.NotEqual("Unknown exercise", e.Name);
            Assert.Subset(new HashSet<Equipment> { Equipment.Dumbbell }, e.Equipment.ToHashSet());
            Assert.DoesNotContain(e.MainMuscle, e.HelperMuscles);
            Assert.Equal(4, e.Sets);
            Assert.Equal(8, e.MinReps);
            Assert.Equal(12, e.MaxReps);
            Assert.Null(e.WeightLb);
            Assert.Null(e.LastTime);
            Assert.Empty(e.LoggedSets);
        });
        Assert.Contains(today.Exercises, e => e.HelperMuscles.Count > 0);
    }

    [Fact]
    public async Task RestDay_SaysSo_AndNamesTheNextTrainingDay()
    {
        var (client, _) = await SignedInClientAsync();
        await CreatePlanAsync(client, PlanFocus.General, DaysFromToday(2, 4));

        var today = await GetTodayAsync(client);

        Assert.True(today.IsRestDay);
        Assert.Equal("Rest day", today.Name);
        Assert.Null(today.Summary);
        Assert.Empty(today.Exercises);
        Assert.Equal(0, today.SetsTotal);
        Assert.Equal(new NextTrainingDayDto(factory.Today.AddDays(2), "Full body"), today.NextTrainingDay);
    }

    [Fact]
    public async Task NoPlan_Returns404()
    {
        var (client, _) = await SignedInClientAsync();

        var response = await client.GetAsync("/api/today");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RegeneratedAfterLoggingASetToday_TodayKeepsTheOldPlan_TomorrowShowsTheNewOne()
    {
        var (client, _) = await SignedInClientAsync();
        var days = DaysFromToday(0, 1, 3);
        var oldPlan = await CreatePlanAsync(client, PlanFocus.General, days);
        var oldDay = oldPlan.Days.Single(d => d.DayOfWeek == factory.Today.DayOfWeek);
        await LogSetTodayAsync(client, oldDay.Exercises[0], 10);

        var regenerate = await client.PostAsJsonAsync(
            "/api/plans/regenerate", Choices(PlanFocus.Strength, days), ApiJson.Options);
        regenerate.EnsureSuccessStatusCode();
        var newPlan = (await regenerate.Content.ReadFromJsonAsync<PlanDto>(ApiJson.Options))!;
        Assert.Equal(factory.Today.AddDays(1), newPlan.StartsOn);

        var today = await GetTodayAsync(client);
        Assert.Equal(oldDay.Exercises.Select(e => e.Id), today.Exercises.Select(e => e.PlannedExerciseId));
        Assert.All(today.Exercises, e => Assert.Equal(3, e.Sets));
        Assert.Equal(1, today.SetsDone);

        factory.Clock.Advance(TimeSpan.FromDays(1));

        var tomorrow = await GetTodayAsync(client);
        var newDay = newPlan.Days.Single(d => d.DayOfWeek == factory.Today.DayOfWeek);
        Assert.Equal(newDay.Exercises.Select(e => e.Id), tomorrow.Exercises.Select(e => e.PlannedExerciseId));
        Assert.All(tomorrow.Exercises, e =>
        {
            Assert.Equal(5, e.Sets);
            Assert.Equal(5, e.MinReps);
            Assert.Equal(5, e.MaxReps);
        });
        Assert.Equal(0, tomorrow.SetsDone);
    }

    [Fact]
    public async Task RestDay_BeforeARegeneratedPlanStarts_NamesTheNewPlansDay()
    {
        var (client, _) = await SignedInClientAsync();
        var plan = await CreatePlanAsync(client, PlanFocus.General, DaysFromToday(0, 3));
        await LogSetTodayAsync(client, plan.Days.Single(d => d.DayOfWeek == factory.Today.DayOfWeek).Exercises[0], 10);

        // Logged today, so the new plan (6 days, push/pull/legs) starts tomorrow.
        var response = await client.PostAsJsonAsync(
            "/api/plans/regenerate", Choices(PlanFocus.General, DaysFromToday(2, 3, 4, 5, 6, 0)), ApiJson.Options);
        response.EnsureSuccessStatusCode();
        var newPlan = (await response.Content.ReadFromJsonAsync<PlanDto>(ApiJson.Options))!;
        factory.Clock.Advance(TimeSpan.FromDays(1));

        var today = await GetTodayAsync(client);

        Assert.True(today.IsRestDay);
        var next = today.NextTrainingDay!;
        Assert.Equal(factory.Today.AddDays(1), next.Date);
        Assert.Equal(newPlan.Days.Single(d => d.DayOfWeek == next.Date.DayOfWeek).Name, next.Name);
        Assert.NotEqual("Full body", next.Name);
    }

    [Fact]
    public async Task LastTimeAndTodaysSets_AreReadFromLoggedSets()
    {
        var (client, userId) = await SignedInClientAsync();
        var plan = await CreatePlanAsync(client, PlanFocus.Muscle, DaysFromToday(0, 2, 4));
        var day = plan.Days.Single(d => d.DayOfWeek == factory.Today.DayOfWeek);
        var (a, b, c) = (day.Exercises[0], day.Exercises[1], day.Exercises[2]);

        // B was done three days ago, A three days ago and again yesterday.
        await LogSetsAsync(
            userId,
            factory.Today.AddDays(-3),
            new LoggedSet(a.ExerciseId, null, 8, 15m),
            new LoggedSet(b.ExerciseId, null, 10, 30m),
            new LoggedSet(b.ExerciseId, null, 9, 30m));
        await LogSetsAsync(
            userId,
            factory.Today.AddDays(-1),
            new LoggedSet(a.ExerciseId, null, 12, 20m),
            new LoggedSet(a.ExerciseId, null, 99, 99m, Deleted: true),
            new LoggedSet(a.ExerciseId, null, 10, 20m),
            new LoggedSet(a.ExerciseId, null, 9, 22.5m));

        // Today: two sets of A for its planned exercise, one of B with no planned
        // exercise, and a deleted one of C.
        await LogSetsAsync(
            userId,
            factory.Today,
            new LoggedSet(a.ExerciseId, a.Id, 12, 20m),
            new LoggedSet(a.ExerciseId, a.Id, 11, 20m),
            new LoggedSet(b.ExerciseId, null, 8, null),
            new LoggedSet(c.ExerciseId, c.Id, 8, 10m, Deleted: true));

        var today = await GetTodayAsync(client);
        var byId = today.Exercises.ToDictionary(e => e.PlannedExerciseId);

        var lastA = byId[a.Id].LastTime!;
        Assert.Equal(factory.Today.AddDays(-1), lastA.Date);
        Assert.Equal([(1, 12, 20m), (3, 10, 20m), (4, 9, 22.5m)], lastA.Sets.Select(s => (s.SetNumber, s.Reps, s.WeightLb!.Value)));

        var lastB = byId[b.Id].LastTime!;
        Assert.Equal(factory.Today.AddDays(-3), lastB.Date);
        Assert.Equal([10, 9], lastB.Sets.Select(s => s.Reps));
        Assert.Null(byId[c.Id].LastTime);

        Assert.Equal([12, 11], byId[a.Id].LoggedSets.Select(s => s.Reps));
        Assert.Equal([8], byId[b.Id].LoggedSets.Select(s => s.Reps));
        Assert.Null(byId[b.Id].LoggedSets[0].WeightLb);
        Assert.Empty(byId[c.Id].LoggedSets);
        Assert.Equal(3, today.SetsDone);
        Assert.Equal(20, today.SetsTotal);
    }

    [Fact]
    public async Task ExtraSets_NeverCountMoreThanThePlannedSets()
    {
        var (client, _) = await SignedInClientAsync();
        var plan = await CreatePlanAsync(client, PlanFocus.General, DaysFromToday(0, 3));
        var first = plan.Days.Single(d => d.DayOfWeek == factory.Today.DayOfWeek).Exercises[0];
        for (var i = 0; i < 5; i++)
        {
            await LogSetTodayAsync(client, first, 10);
        }

        var today = await GetTodayAsync(client);

        Assert.Equal(5, today.Exercises[0].LoggedSets.Count);
        Assert.Equal(3, today.SetsDone);
    }

    [Fact]
    public async Task AnotherUser_NeverSeesMyWorkoutOrSets()
    {
        var (mine, myId) = await SignedInClientAsync();
        var myPlan = await CreatePlanAsync(mine, PlanFocus.Muscle, DaysFromToday(0, 2, 4));
        var (theirs, _) = await SignedInClientAsync();

        // No plan of their own: they get "no plan", not my workout.
        Assert.Equal(HttpStatusCode.NotFound, (await theirs.GetAsync("/api/today")).StatusCode);

        // With their own plan, my sets for the same exercises never show.
        var theirPlan = await CreatePlanAsync(theirs, PlanFocus.Muscle, DaysFromToday(0, 2, 4));
        var theirDay = theirPlan.Days.Single(d => d.DayOfWeek == factory.Today.DayOfWeek);
        foreach (var date in new[] { factory.Today.AddDays(-1), factory.Today })
        {
            await LogSetsAsync(
                myId,
                date,
                [.. theirDay.Exercises.Select(e => new LoggedSet(e.ExerciseId, null, 10, 25m))]);
        }

        var theirToday = await GetTodayAsync(theirs);
        Assert.Equal(theirDay.Exercises.Select(e => e.Id), theirToday.Exercises.Select(e => e.PlannedExerciseId));
        Assert.All(theirToday.Exercises, e =>
        {
            Assert.Null(e.LastTime);
            Assert.Empty(e.LoggedSets);
        });
        Assert.Equal(0, theirToday.SetsDone);

        var myToday = await GetTodayAsync(mine);
        Assert.Equal(
            myPlan.Days.Single(d => d.DayOfWeek == factory.Today.DayOfWeek).Exercises.Select(e => e.Id),
            myToday.Exercises.Select(e => e.PlannedExerciseId));
    }

    [Fact]
    public async Task SignedOut_Returns401()
    {
        var client = factory.CreateBrowserClientWithLocalDate();

        var response = await client.GetAsync("/api/today");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task WithoutTheLocalDateHeader_Returns400()
    {
        var client = factory.CreateBrowserClient();
        await RegisterAsync(client);

        var response = await client.GetAsync("/api/today");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(LocalDateHeader.Name, await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ARestDay_CarriesWhatThisUserDidInTheLastThreeDays_ForTheMuscleMap()
    {
        var (client, userId) = await SignedInClientAsync();
        var (other, otherId) = await SignedInClientAsync();
        var plan = await CreatePlanAsync(client, PlanFocus.Muscle, DaysFromToday(1, 3));
        await CreatePlanAsync(other, PlanFocus.Muscle, DaysFromToday(1, 3));
        var exercise = plan.Days[0].Exercises[0];
        var set = new LoggedSet(exercise.ExerciseId, null, 10, null);
        var today = (await GetTodayAsync(client)).Date;
        await LogSetsAsync(userId, today.AddDays(-1), set, set, set with { Deleted = true });
        await LogSetsAsync(userId, today.AddDays(-4), set);
        await LogSetsAsync(otherId, today.AddDays(-2), set);

        var rest = await GetTodayAsync(client);

        Assert.True(rest.IsRestDay);
        var recent = Assert.Single(rest.RecentWork);
        Assert.Equal((today.AddDays(-1), 2), (recent.Date, recent.Sets));
        var preview = Assert.IsType<DayPreviewDto>(rest.UpNext);
        Assert.Contains(preview.Exercises, e => e.HelperMuscles.Count > 0);
    }

    // Helpers

    /// <summary>A set to insert: its exercise, planned exercise (or none), reps and weight.</summary>
    private sealed record LoggedSet(Guid ExerciseId, Guid? PlannedExerciseId, int Reps, decimal? WeightLb, bool Deleted = false);

    /// <summary>The weekdays of today plus each offset, for example (0, 2, 4).</summary>
    private DayOfWeek[] DaysFromToday(params int[] offsets) =>
        [.. offsets.Select(o => factory.Today.AddDays(o).DayOfWeek)];

    private static PlanChoicesRequest Choices(PlanFocus focus, DayOfWeek[] days) =>
        new(focus, days, [Equipment.Dumbbell]);

    private static async Task<PlanDto> CreatePlanAsync(HttpClient client, PlanFocus focus, DayOfWeek[] days)
    {
        var response = await client.PostAsJsonAsync("/api/plans", Choices(focus, days), ApiJson.Options);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PlanDto>(ApiJson.Options))!;
    }

    private static async Task<TodayDto> GetTodayAsync(HttpClient client)
    {
        var response = await client.GetAsync("/api/today");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TodayDto>(ApiJson.Options))!;
    }

    /// <summary>Logs a set of a planned exercise on today's workout through the API, with 20 lb unless it lifts no weight.</summary>
    private static async Task LogSetTodayAsync(HttpClient client, PlannedExerciseDto exercise, int reps)
    {
        var request = new LogSetRequest(
            Guid.NewGuid(), exercise.Id, reps, EquipmentNeeds.UsesWeight(exercise.Equipment) ? 20m : null);
        var response = await client.PostAsJsonAsync("/api/sets", request, ApiJson.Options);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    /// <summary>
    /// Inserts sets into the user's session on a date (creating the session),
    /// numbered 1, 2, 3… per exercise in the order given.
    /// </summary>
    private async Task LogSetsAsync(Guid userId, DateOnly date, params LoggedSet[] sets)
    {
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var session = await db.WorkoutSessions.SingleOrDefaultAsync(s => s.UserId == userId && s.Date == date);
            if (session is null)
            {
                session = new WorkoutSession { Id = Guid.NewGuid(), UserId = userId, Date = date, StartedAt = factory.Clock.GetUtcNow() };
                db.WorkoutSessions.Add(session);
            }

            var existing = await db.SetLogs.Where(l => l.WorkoutSessionId == session.Id).ToListAsync();
            var now = factory.Clock.GetUtcNow();
            foreach (var set in sets)
            {
                var number = existing.Count(l => l.ExerciseId == set.ExerciseId) + 1;
                var log = new SetLog
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    WorkoutSessionId = session.Id,
                    ExerciseId = set.ExerciseId,
                    PlannedExerciseId = set.PlannedExerciseId,
                    SetNumber = number,
                    Reps = set.Reps,
                    WeightLb = set.WeightLb,
                    CompletedAt = now,
                    UpdatedAt = now,
                    DeletedAt = set.Deleted ? now : null,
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
        await RegisterAsync(client);
        var me = await client.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me");
        return (client, me!.Id);
    }

    private static async Task RegisterAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest { Email = $"user-{Guid.NewGuid():N}@example.test", Password = "correct horse battery" });
        response.EnsureSuccessStatusCode();
    }
}
