using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;
using WorkoutTracker.Shared.Time;

namespace WorkoutTracker.IntegrationTests;

/// <summary>
/// Logging, editing and deleting sets through /api/sets (issue #20). Every
/// test signs up new users and picks training days relative to
/// <see cref="TestAppFactory.Today"/>, so tests can share the factory's clock.
/// </summary>
public class SetLoggingTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    private const string Password = "correct horse battery";

    [Fact]
    public async Task OneClick_LogsThePrescribedRepsAndStartingWeight_EachSetItsOwnRow()
    {
        var user = await SignUpAsync();
        var exercise = await WeightedExerciseTodayAsync(user.Client);

        var first = await LogAsync(user.Client, exercise.PlannedExerciseId, exercise.MaxReps, 20m);
        var second = await LogAsync(user.Client, exercise.PlannedExerciseId, exercise.MaxReps, 20m);

        Assert.Equal((factory.Today, exercise.ExerciseId, exercise.PlannedExerciseId, 1, 12, 20m), (first.Date, first.ExerciseId, first.PlannedExerciseId, first.SetNumber, first.Reps, first.WeightLb));
        Assert.Equal(2, second.SetNumber);

        // The plan has no weight yet, so the weight typed is the starting weight, not an adjustment.
        Assert.False(first.WasAdjusted);
        Assert.False(second.WasAdjusted);
        Assert.Null(first.DeletedAt);

        var today = await GetTodayAsync(user.Client);
        Assert.Equal(2, today.SetsDone);
        Assert.Equal([first.Id, second.Id], today.Exercises.Single(e => e.PlannedExerciseId == exercise.PlannedExerciseId).LoggedSets.Select(s => s.Id));

        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var rows = await db.SetLogs.Where(l => l.UserId == user.Id).ToListAsync();
            Assert.Equal(2, rows.Count);
            Assert.Single(rows.Select(r => r.WorkoutSessionId).Distinct());
        }
    }

    [Theory]
    [InlineData(12, 50, false)]
    [InlineData(10, 50, true)]
    [InlineData(8, 50, true)]
    [InlineData(13, 50, true)]
    [InlineData(12, 55, true)]
    [InlineData(12, 45, true)]
    public async Task WasAdjusted_IsTrueWhenRepsOrWeightDifferFromThePlan(int reps, int weightLb, bool adjusted)
    {
        var user = await SignUpAsync();
        var exercise = await WeightedExerciseTodayAsync(user.Client);
        await SetPlannedWeightAsync(exercise.PlannedExerciseId, 50m);

        var set = await LogAsync(user.Client, exercise.PlannedExerciseId, reps, weightLb);

        Assert.Equal(adjusted, set.WasAdjusted);
        Assert.Equal(adjusted, await StoredWasAdjustedAsync(set.Id));
    }

    [Fact]
    public async Task Edit_ChangesRepsAndWeight_AndWorksOutWasAdjustedAgain()
    {
        var user = await SignUpAsync();
        var exercise = await WeightedExerciseTodayAsync(user.Client);
        await SetPlannedWeightAsync(exercise.PlannedExerciseId, 50m);
        var set = await LogAsync(user.Client, exercise.PlannedExerciseId, 12, 50m);
        factory.Clock.Advance(TimeSpan.FromMinutes(1));

        var edited = await EditAsync(user.Client, set.Id, 9, 47.5m);

        Assert.Equal((9, 47.5m, true), (edited.Reps, edited.WeightLb, edited.WasAdjusted));
        Assert.Equal(set.SetNumber, edited.SetNumber);
        Assert.Equal(set.CompletedAt, edited.CompletedAt);

        var back = await EditAsync(user.Client, set.Id, 12, 50m);
        Assert.False(back.WasAdjusted);

        var today = await GetTodayAsync(user.Client);
        var shown = today.Exercises.Single(e => e.PlannedExerciseId == exercise.PlannedExerciseId).LoggedSets.Single();
        Assert.Equal((12, 50m), (shown.Reps, shown.WeightLb));

        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var row = await db.SetLogs.SingleAsync(l => l.Id == set.Id);
            Assert.True(row.UpdatedAt > row.CompletedAt);
        }
    }

    [Fact]
    public async Task Delete_KeepsTheRowWithDeletedAt_AndTheSetNoLongerCounts()
    {
        var user = await SignUpAsync();
        var exercise = await WeightedExerciseTodayAsync(user.Client);
        var kept = await LogAsync(user.Client, exercise.PlannedExerciseId, 12, 20m);
        var deleted = await LogAsync(user.Client, exercise.PlannedExerciseId, 12, 20m);

        Assert.Equal(HttpStatusCode.NoContent, (await user.Client.DeleteAsync($"/api/sets/{deleted.Id}")).StatusCode);

        var today = await GetTodayAsync(user.Client);
        Assert.Equal(1, today.SetsDone);
        Assert.Equal([kept.Id], today.Exercises.SelectMany(e => e.LoggedSets).Select(s => s.Id));
        Assert.Equal([kept.Id], (await GetOnDateAsync(user.Client, factory.Today)).Select(s => s.Id));

        // The row is kept and can still be read by its owner, marked as deleted.
        var read = await user.Client.GetFromJsonAsync<SetLogDto>($"/api/sets/{deleted.Id}", ApiJson.Options);
        Assert.NotNull(read!.DeletedAt);
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var row = await db.SetLogs.SingleAsync(l => l.Id == deleted.Id);
            Assert.Equal(read.DeletedAt, row.DeletedAt);
        }

        // Deleting again changes nothing; a deleted set can't be edited.
        Assert.Equal(HttpStatusCode.NoContent, (await user.Client.DeleteAsync($"/api/sets/{deleted.Id}")).StatusCode);
        Assert.Equal(read.DeletedAt, (await user.Client.GetFromJsonAsync<SetLogDto>($"/api/sets/{deleted.Id}", ApiJson.Options))!.DeletedAt);
        Assert.Equal(HttpStatusCode.NotFound, (await PutAsync(user.Client, deleted.Id, 10, 20m)).StatusCode);

        // A new set takes the next number after the sets still counting.
        var next = await LogAsync(user.Client, exercise.PlannedExerciseId, 12, 20m);
        Assert.Equal(2, next.SetNumber);
    }

    [Fact]
    public async Task SameSetSentTwice_IsLoggedOnce()
    {
        var user = await SignUpAsync();
        var exercise = await WeightedExerciseTodayAsync(user.Client);
        var request = new LogSetRequest(Guid.NewGuid(), exercise.PlannedExerciseId, 12, 20m);

        var first = await PostAsync(user.Client, request);
        var again = await PostAsync(user.Client, request with { Reps = 3 });

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        var sent = (await again.Content.ReadFromJsonAsync<SetLogDto>(ApiJson.Options))!;
        Assert.Equal((request.Id, 12, 1), (sent.Id, sent.Reps, sent.SetNumber));
        Assert.Equal(1, (await GetTodayAsync(user.Client)).SetsDone);

        // Sent at the same moment, too.
        var racing = new LogSetRequest(Guid.NewGuid(), exercise.PlannedExerciseId, 12, 20m);
        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => PostAsync(user.Client, racing)));
        Assert.All(responses, r => Assert.True(r.IsSuccessStatusCode, $"Got {(int)r.StatusCode}."));
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(2, (await GetTodayAsync(user.Client)).SetsDone);
    }

    [Fact]
    public async Task FirstSetCreatesTheDaysSession_LaterSetsJoinIt()
    {
        var user = await SignUpAsync();
        var plan = await CreatePlanAsync(user.Client, PlanFocus.Muscle, DaysFromToday(0, 2, 4));
        var day = plan.Days.Single(d => d.DayOfWeek == factory.Today.DayOfWeek);
        var exercises = (await GetTodayAsync(user.Client)).Exercises;

        foreach (var exercise in exercises)
        {
            await LogAsync(user.Client, exercise.PlannedExerciseId, exercise.MaxReps, EquipmentNeeds.UsesWeight(exercise.Equipment) ? 20m : null);
        }

        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var session = await db.WorkoutSessions.Include(s => s.SetLogs).SingleAsync(s => s.UserId == user.Id);
            Assert.Equal(factory.Today, session.Date);
            Assert.Equal(day.Id, session.PlanDayId);
            Assert.Equal(exercises.Count, session.SetLogs.Count);
        }
    }

    [Fact]
    public async Task SetsFromTwoTabsAtOnce_ShareTheDaysOneSession()
    {
        var user = await SignUpAsync();
        var exercise = await WeightedExerciseTodayAsync(user.Client);
        var secondTab = factory.CreateBrowserClientWithLocalDate();
        (await secondTab.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = user.Email, Password = Password })).EnsureSuccessStatusCode();

        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(i => PostAsync(
            i % 2 == 0 ? user.Client : secondTab,
            new LogSetRequest(Guid.NewGuid(), exercise.PlannedExerciseId, 12, 20m))));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var session = await db.WorkoutSessions.Include(s => s.SetLogs).SingleAsync(s => s.UserId == user.Id);
            Assert.Equal(10, session.SetLogs.Count);
        }

        Assert.Equal(10, (await GetTodayAsync(user.Client)).Exercises.Single(e => e.PlannedExerciseId == exercise.PlannedExerciseId).LoggedSets.Count);
    }

    [Fact]
    public async Task BodyweightExercise_TakesNoWeight()
    {
        var user = await SignUpAsync();
        await CreatePlanAsync(user.Client, PlanFocus.General, DaysFromToday(0, 3), equipment: []);
        var exercise = (await GetTodayAsync(user.Client)).Exercises[0];
        Assert.False(EquipmentNeeds.UsesWeight(exercise.Equipment));

        var withWeight = await PostAsync(user.Client, new LogSetRequest(Guid.NewGuid(), exercise.PlannedExerciseId, 10, 20m));
        Assert.Equal(HttpStatusCode.BadRequest, withWeight.StatusCode);
        Assert.Contains("don't take a weight", await withWeight.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        var set = await LogAsync(user.Client, exercise.PlannedExerciseId, 10, null);
        Assert.Null(set.WeightLb);
        Assert.False(set.WasAdjusted);
        Assert.Equal(HttpStatusCode.BadRequest, (await PutAsync(user.Client, set.Id, 10, 5m)).StatusCode);
    }

    [Theory]
    [InlineData(12, null, "Enter a weight")]
    [InlineData(12, 0, "more than 0")]
    [InlineData(12, -5, "more than 0")]
    [InlineData(12, 2001, "at most 2000 lb")]
    [InlineData(0, 20, "Reps must be")]
    [InlineData(1001, 20, "Reps must be")]
    public async Task RepsAndWeightOutsideTheLimits_Return400(int reps, int? weightLb, string message)
    {
        var user = await SignUpAsync();
        var exercise = await WeightedExerciseTodayAsync(user.Client);

        var response = await PostAsync(user.Client, new LogSetRequest(Guid.NewGuid(), exercise.PlannedExerciseId, reps, weightLb));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal(0, (await GetTodayAsync(user.Client)).SetsDone);
    }

    [Fact]
    public async Task ExerciseNotOnTodaysWorkout_Returns404()
    {
        var user = await SignUpAsync();
        var plan = await CreatePlanAsync(user.Client, PlanFocus.Muscle, DaysFromToday(1, 3));
        var tomorrows = plan.Days[0].Exercises.First(e => EquipmentNeeds.UsesWeight(e.Equipment));

        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(user.Client, new LogSetRequest(Guid.NewGuid(), tomorrows.Id, 12, 20m))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(user.Client, new LogSetRequest(Guid.NewGuid(), Guid.NewGuid(), 12, 20m))).StatusCode);

        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            Assert.False(await db.WorkoutSessions.AnyAsync(s => s.UserId == user.Id));
        }
    }

    [Fact]
    public async Task AnotherUser_CannotReadEditDeleteOrReuseMySets_OrLogToMyPlan()
    {
        var me = await SignUpAsync();
        var mine = await WeightedExerciseTodayAsync(me.Client);
        var set = await LogAsync(me.Client, mine.PlannedExerciseId, 12, 20m);
        var them = await SignUpAsync();
        var theirs = await WeightedExerciseTodayAsync(them.Client);

        Assert.Equal(HttpStatusCode.NotFound, (await them.Client.GetAsync($"/api/sets/{set.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PutAsync(them.Client, set.Id, 1, 999m)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await them.Client.DeleteAsync($"/api/sets/{set.Id}")).StatusCode);
        Assert.Empty(await GetOnDateAsync(them.Client, factory.Today));

        // My set's ID, on their own exercise: refused, and my set is untouched.
        Assert.Equal(HttpStatusCode.Conflict, (await PostAsync(them.Client, new LogSetRequest(set.Id, theirs.PlannedExerciseId, 1, 1m))).StatusCode);

        // My planned exercise: not on their workout.
        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(them.Client, new LogSetRequest(Guid.NewGuid(), mine.PlannedExerciseId, 12, 20m))).StatusCode);

        var after = await me.Client.GetFromJsonAsync<SetLogDto>($"/api/sets/{set.Id}", ApiJson.Options);
        Assert.Equal(set, after);
        Assert.Equal(1, (await GetTodayAsync(me.Client)).SetsDone);
        Assert.Equal(0, (await GetTodayAsync(them.Client)).SetsDone);

        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            Assert.False(await db.SetLogs.AnyAsync(l => l.UserId == them.Id));
            Assert.False(await db.WorkoutSessions.AnyAsync(s => s.UserId == them.Id));
        }
    }

    [Fact]
    public async Task SignedOut_Returns401()
    {
        var client = factory.CreateBrowserClientWithLocalDate();
        var id = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.Unauthorized, (await PostAsync(client, new LogSetRequest(id, Guid.NewGuid(), 12, 20m))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"/api/sets/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"/api/sets?date={LocalDateHeader.ToHeaderValue(factory.Today)}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await PutAsync(client, id, 12, 20m)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync($"/api/sets/{id}")).StatusCode);
    }

    [Fact]
    public async Task LoggingWithoutTheLocalDateHeader_Returns400()
    {
        var user = await SignUpAsync();
        var exercise = await WeightedExerciseTodayAsync(user.Client);
        var noDate = factory.CreateBrowserClient();
        (await noDate.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = user.Email, Password = Password })).EnsureSuccessStatusCode();

        var response = await PostAsync(noDate, new LogSetRequest(Guid.NewGuid(), exercise.PlannedExerciseId, 12, 20m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(LocalDateHeader.Name, await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    // Helpers

    private sealed record User(HttpClient Client, Guid Id, string Email);

    private DayOfWeek[] DaysFromToday(params int[] offsets) =>
        [.. offsets.Select(o => factory.Today.AddDays(o).DayOfWeek)];

    /// <summary>Creates a Muscle plan with dumbbells that trains today, and returns today's first exercise with a weight.</summary>
    private async Task<TodayExerciseDto> WeightedExerciseTodayAsync(HttpClient client)
    {
        await CreatePlanAsync(client, PlanFocus.Muscle, DaysFromToday(0, 2, 4));
        return (await GetTodayAsync(client)).Exercises.First(e => EquipmentNeeds.UsesWeight(e.Equipment));
    }

    private static async Task<PlanDto> CreatePlanAsync(
        HttpClient client, PlanFocus focus, DayOfWeek[] days, Equipment[]? equipment = null)
    {
        var response = await client.PostAsJsonAsync(
            "/api/plans", new PlanChoicesRequest(focus, days, equipment ?? [Equipment.Dumbbell]), ApiJson.Options);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PlanDto>(ApiJson.Options))!;
    }

    private static async Task<TodayDto> GetTodayAsync(HttpClient client)
    {
        var response = await client.GetAsync("/api/today");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TodayDto>(ApiJson.Options))!;
    }

    private static async Task<IReadOnlyList<SetLogDto>> GetOnDateAsync(HttpClient client, DateOnly date) =>
        (await client.GetFromJsonAsync<List<SetLogDto>>($"/api/sets?date={LocalDateHeader.ToHeaderValue(date)}", ApiJson.Options))!;

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, LogSetRequest request) =>
        client.PostAsJsonAsync("/api/sets", request, ApiJson.Options);

    private static Task<HttpResponseMessage> PutAsync(HttpClient client, Guid setId, int reps, decimal? weightLb) =>
        client.PutAsJsonAsync($"/api/sets/{setId}", new EditSetRequest(reps, weightLb), ApiJson.Options);

    private static async Task<SetLogDto> LogAsync(HttpClient client, Guid plannedExerciseId, int reps, decimal? weightLb)
    {
        var response = await PostAsync(client, new LogSetRequest(Guid.NewGuid(), plannedExerciseId, reps, weightLb));
        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<SetLogDto>(ApiJson.Options))!;
    }

    private static async Task<SetLogDto> EditAsync(HttpClient client, Guid setId, int reps, decimal? weightLb)
    {
        var response = await PutAsync(client, setId, reps, weightLb);
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<SetLogDto>(ApiJson.Options))!;
    }

    /// <summary>Gives a planned exercise a target weight. Weight suggestions (#27) will set these; until then tests do.</summary>
    private async Task SetPlannedWeightAsync(Guid plannedExerciseId, decimal weightLb)
    {
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var planned = await db.PlannedExercises.SingleAsync(e => e.Id == plannedExerciseId);
            planned.WeightLb = weightLb;
            await db.SaveChangesAsync();
        }
    }

    private async Task<bool> StoredWasAdjustedAsync(Guid setId)
    {
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            return (await db.SetLogs.SingleAsync(l => l.Id == setId)).WasAdjusted;
        }
    }

    private async Task<User> SignUpAsync()
    {
        var client = factory.CreateBrowserClientWithLocalDate();
        var email = $"user-{Guid.NewGuid():N}@example.test";
        (await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { Email = email, Password = Password })).EnsureSuccessStatusCode();
        var me = await client.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me");
        return new User(client, me!.Id, email);
    }
}
