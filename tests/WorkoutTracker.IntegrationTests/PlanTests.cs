using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.IntegrationTests;

/// <summary>
/// Creating, regenerating and reading a plan (issue #18). Every test signs up
/// new users, so tests in this class can share the factory's clock; a test
/// that moves the clock reads <see cref="TestAppFactory.Today"/> afterwards.
/// </summary>
public class PlanTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    private static readonly PlanChoicesRequest ThreeDays = new(
        PlanFocus.General,
        [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday],
        [Equipment.Dumbbell, Equipment.Barbell]);

    private static readonly PlanChoicesRequest FourDaysMuscle = new(
        PlanFocus.Muscle,
        [DayOfWeek.Tuesday, DayOfWeek.Monday, DayOfWeek.Thursday, DayOfWeek.Friday],
        [Equipment.Cable, Equipment.Machine]);

    private static readonly string[] TwoDayNames = ["Monday", "Thursday"];

    [Fact]
    public async Task Create_FirstPlan_StartsToday()
    {
        var (client, _) = await SignedInClientAsync();

        var response = await client.PostAsJsonAsync("/api/plans", ThreeDays, ApiJson.Options);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var plan = await ReadPlanAsync(response);
        Assert.Equal(factory.Today, plan.StartsOn);
        Assert.Null(plan.EndedOn);
        Assert.Equal(PlanFocus.General, plan.Focus);
        Assert.Equal(3, plan.DaysPerWeek);
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday], plan.Days.Select(d => d.DayOfWeek));
        Assert.All(plan.Days.SelectMany(d => d.Exercises), e =>
        {
            Assert.False(string.IsNullOrWhiteSpace(e.Name));
            Assert.NotEqual("Unknown exercise", e.Name);
            Assert.Equal(3, e.Sets);
            Assert.Equal(10, e.RepsLow);
            Assert.Equal(10, e.RepsHigh);
            Assert.Null(e.WeightLb);
        });

        var current = await GetCurrentAsync(client);
        Assert.Equal(plan.Id, current!.Id);
        Assert.Equal(plan.Days.SelectMany(d => d.Exercises).Select(e => e.Id), current.Days.SelectMany(d => d.Exercises).Select(e => e.Id));
    }

    [Fact]
    public async Task Create_ShowsTheRepRangeFromTheFocus_AndSortsDaysMondayFirst()
    {
        var (client, _) = await SignedInClientAsync();

        var plan = await CreateAsync(client, FourDaysMuscle);

        Assert.Equal(
            [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Friday],
            plan.Days.Select(d => d.DayOfWeek));
        Assert.All(plan.Days.SelectMany(d => d.Exercises), e =>
        {
            Assert.Equal(4, e.Sets);
            Assert.Equal(8, e.RepsLow);
            Assert.Equal(12, e.RepsHigh);
            Assert.Subset(new HashSet<Equipment> { Equipment.Cable, Equipment.Machine }, e.Equipment.ToHashSet());
        });
    }

    [Fact]
    public async Task Create_WithInvalidChoices_Returns400WithTheReasons()
    {
        var (client, _) = await SignedInClientAsync();
        var oneDay = ThreeDays with { TrainingDays = [DayOfWeek.Monday] };

        var response = await client.PostAsJsonAsync("/api/plans", oneDay, ApiJson.Options);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Pick between 2 and 6 training days.", body, StringComparison.Ordinal);
        Assert.Null(await GetCurrentAsync(client));
    }

    [Fact]
    public async Task Create_WithBenchButNoRack_UsesBenchExercisesAndNeverBackSquats()
    {
        // #41: the maintainer's setup. Endurance on 6 days uses the most exercises.
        var (client, _) = await SignedInClientAsync();
        Equipment[] has = [Equipment.Dumbbell, Equipment.Barbell, Equipment.Bench];
        var choices = new PlanChoicesRequest(
            PlanFocus.Endurance,
            [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday],
            has);

        var plan = await CreateAsync(client, choices);

        var exercises = plan.Days.SelectMany(d => d.Exercises).ToList();
        Assert.All(plan.Days, d => Assert.Equal(6, d.Exercises.Count));
        Assert.All(exercises, e => Assert.Subset(has.ToHashSet(), e.Equipment.ToHashSet()));
        Assert.DoesNotContain(exercises, e => e.Name == "Barbell back squat");
        Assert.Contains(exercises, e => e.Equipment.SequenceEqual([Equipment.Dumbbell, Equipment.Bench]));
    }

    [Fact]
    public async Task Create_WithBarbellAndSquatRack_CanUseBackSquats()
    {
        var (client, _) = await SignedInClientAsync();
        var choices = new PlanChoicesRequest(
            PlanFocus.Strength,
            [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Friday],
            [Equipment.Barbell, Equipment.SquatRack, Equipment.PullUpBar]);

        var plan = await CreateAsync(client, choices);

        var squat = plan.Days.SelectMany(d => d.Exercises).First(e => e.Name == "Barbell back squat");
        Assert.Equal([Equipment.Barbell, Equipment.SquatRack], squat.Equipment);
        Assert.Contains(plan.Days.SelectMany(d => d.Exercises), e => e.Equipment.SequenceEqual([Equipment.PullUpBar]));
    }

    [Fact]
    public async Task Create_WithAWorkoutLength_SizesEveryDayToFit()
    {
        var (client, _) = await SignedInClientAsync();

        // 15 minutes of muscle building holds 6 sets.
        var plan = await CreateAsync(client, ThreeDays with { Focus = PlanFocus.Muscle, MinutesPerWorkout = 15 });

        Assert.All(plan.Days, d => Assert.Equal(6, d.Exercises.Sum(e => e.Sets)));
        Assert.Equal(15, (await GetCurrentAsync(client))!.MinutesPerWorkout);
    }

    [Fact]
    public async Task Create_WithALengthThatIsNotOffered_Returns400()
    {
        var (client, _) = await SignedInClientAsync();

        var response = await client.PostAsJsonAsync("/api/plans", ThreeDays with { MinutesPerWorkout = 50 }, ApiJson.Options);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WhenAPlanExists_Returns409AndKeepsThePlan()
    {
        var (client, _) = await SignedInClientAsync();
        var first = await CreateAsync(client, ThreeDays);

        var response = await client.PostAsJsonAsync("/api/plans", FourDaysMuscle, ApiJson.Options);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(first.Id, (await GetCurrentAsync(client))!.Id);
    }

    [Fact]
    public async Task GetCurrent_WithNoPlan_Returns404()
    {
        var (client, _) = await SignedInClientAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/plans/current")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/plans/next")).StatusCode);
    }

    [Fact]
    public async Task Regenerate_WithNoPlan_Returns404()
    {
        var (client, _) = await SignedInClientAsync();

        var response = await client.PostAsJsonAsync("/api/plans/regenerate", ThreeDays, ApiJson.Options);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Regenerate_WithNothingLoggedToday_StartsTodayAndEndsTheOldPlanYesterday()
    {
        var (client, userId) = await SignedInClientAsync();
        var old = await CreateAsync(client, ThreeDays);
        factory.Clock.Advance(TimeSpan.FromDays(2));
        var today = factory.Today;

        var fresh = await RegenerateAsync(client, FourDaysMuscle);

        Assert.Equal(today, fresh.StartsOn);
        Assert.Null(fresh.EndedOn);
        Assert.Equal(PlanFocus.Muscle, fresh.Focus);
        Assert.Equal(today.AddDays(-1), (await PlanRowAsync(old.Id)).EndedOn);
        Assert.Equal(fresh.Id, (await GetCurrentAsync(client))!.Id);
        Assert.Null(await GetNextAsync(client));
        Assert.Equal(1, await OpenPlanCountAsync(userId));
    }

    [Fact]
    public async Task Regenerate_WithASetLoggedToday_KeepsTodayOnTheOldPlanAndStartsTomorrow()
    {
        var (client, userId) = await SignedInClientAsync();
        var old = await CreateAsync(client, ThreeDays);
        factory.Clock.Advance(TimeSpan.FromDays(1));
        var today = factory.Today;
        await LogSetAsync(userId, old, today);

        var fresh = await RegenerateAsync(client, FourDaysMuscle);

        Assert.Equal(today.AddDays(1), fresh.StartsOn);
        Assert.Equal(today, (await PlanRowAsync(old.Id)).EndedOn);

        // Today still follows the old plan; the new one is "next".
        var current = await GetCurrentAsync(client);
        Assert.Equal(old.Id, current!.Id);
        Assert.Equal(today, current.EndedOn);
        Assert.Equal(fresh.Id, (await GetNextAsync(client))!.Id);

        // Tomorrow the new plan applies.
        factory.Clock.Advance(TimeSpan.FromDays(1));
        Assert.Equal(fresh.Id, (await GetCurrentAsync(client))!.Id);
        Assert.Null(await GetNextAsync(client));
    }

    [Fact]
    public async Task RegenerateTwiceInADay_WithNothingLogged_TheLatestPlanAppliesToday()
    {
        var (client, userId) = await SignedInClientAsync();
        var first = await CreateAsync(client, ThreeDays);
        var today = factory.Today;

        var second = await RegenerateAsync(client, FourDaysMuscle);
        var third = await RegenerateAsync(client, ThreeDays);

        Assert.Equal(today, second.StartsOn);
        Assert.Equal(today, third.StartsOn);

        // The earlier plans started today but ended yesterday: they never apply.
        Assert.Equal(today.AddDays(-1), (await PlanRowAsync(first.Id)).EndedOn);
        Assert.Equal(today.AddDays(-1), (await PlanRowAsync(second.Id)).EndedOn);
        Assert.Equal(third.Id, (await GetCurrentAsync(client))!.Id);
        Assert.Equal(1, await OpenPlanCountAsync(userId));
    }

    [Fact]
    public async Task RegenerateTwiceInADay_WithASetLogged_TodayStaysOnTheOriginalPlan()
    {
        var (client, userId) = await SignedInClientAsync();
        var original = await CreateAsync(client, ThreeDays);
        factory.Clock.Advance(TimeSpan.FromDays(1));
        var today = factory.Today;
        await LogSetAsync(userId, original, today);

        var second = await RegenerateAsync(client, FourDaysMuscle);
        var third = await RegenerateAsync(client, ThreeDays);

        Assert.Equal(today.AddDays(1), second.StartsOn);
        Assert.Equal(today.AddDays(1), third.StartsOn);
        Assert.Equal(today, (await PlanRowAsync(original.Id)).EndedOn);
        Assert.Equal(today, (await PlanRowAsync(second.Id)).EndedOn);
        Assert.Equal(original.Id, (await GetCurrentAsync(client))!.Id);
        Assert.Equal(third.Id, (await GetNextAsync(client))!.Id);
        Assert.Equal(1, await OpenPlanCountAsync(userId));
    }

    [Fact]
    public async Task Regenerate_AfterTheOnlySetTodayWasDeleted_StartsTodayAndEndsEveryOlderPlan()
    {
        var (client, userId) = await SignedInClientAsync();
        var original = await CreateAsync(client, ThreeDays);
        factory.Clock.Advance(TimeSpan.FromDays(1));
        var today = factory.Today;
        var setId = await LogSetAsync(userId, original, today);
        var second = await RegenerateAsync(client, FourDaysMuscle);
        await DeleteSetAsync(setId);

        var third = await RegenerateAsync(client, ThreeDays);

        // A deleted set does not count, so the new plan starts today and no
        // older plan may still cover today.
        Assert.Equal(today, third.StartsOn);
        Assert.Equal(today.AddDays(-1), (await PlanRowAsync(original.Id)).EndedOn);
        Assert.Equal(today.AddDays(-1), (await PlanRowAsync(second.Id)).EndedOn);
        Assert.Equal(third.Id, (await GetCurrentAsync(client))!.Id);
        Assert.Null(await GetNextAsync(client));
    }

    [Fact]
    public async Task Regenerate_NeverChangesPastSessionsOrSetLogs()
    {
        var (client, userId) = await SignedInClientAsync();
        var old = await CreateAsync(client, ThreeDays);
        var loggedOn = factory.Today;
        await LogSetAsync(userId, old, loggedOn);
        factory.Clock.Advance(TimeSpan.FromDays(1));
        await LogSetAsync(userId, old, factory.Today);
        var before = await SnapshotLogsAsync(userId);

        await RegenerateAsync(client, FourDaysMuscle);
        await RegenerateAsync(client, ThreeDays);

        Assert.Equal(2, before.Sessions.Count);
        Assert.Equal(2, before.Sets.Count);
        var after = await SnapshotLogsAsync(userId);
        Assert.Equal(before.Sessions, after.Sessions);
        Assert.Equal(before.Sets, after.Sets);

        // The old plan's days and exercises are kept, so the logs still point at them.
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var oldDayIds = old.Days.Select(d => d.Id).ToList();
            Assert.Equal(oldDayIds.Count, await db.PlanDays.CountAsync(d => oldDayIds.Contains(d.Id)));
        }
    }

    [Fact]
    public async Task Users_CanOnlyReadAndChangeTheirOwnPlans()
    {
        var (alice, aliceId) = await SignedInClientAsync();
        var (bob, bobId) = await SignedInClientAsync();
        var alicePlan = await CreateAsync(alice, ThreeDays);

        // Bob sees no plan and has nothing to regenerate.
        Assert.Null(await GetCurrentAsync(bob));
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await bob.PostAsJsonAsync("/api/plans/regenerate", FourDaysMuscle, ApiJson.Options)).StatusCode);

        // Alice's plan does not stop Bob from creating his own.
        var bobPlan = await CreateAsync(bob, FourDaysMuscle);
        Assert.NotEqual(alicePlan.Id, bobPlan.Id);

        // Bob logging a set today does not change when Alice's new plan starts,
        // and Bob regenerating does not touch Alice's plan.
        await LogSetAsync(bobId, bobPlan, factory.Today);
        await RegenerateAsync(bob, ThreeDays);
        Assert.Null((await PlanRowAsync(alicePlan.Id)).EndedOn);
        Assert.Equal(alicePlan.Id, (await GetCurrentAsync(alice))!.Id);

        var aliceNew = await RegenerateAsync(alice, FourDaysMuscle);
        Assert.Equal(factory.Today, aliceNew.StartsOn);
        Assert.Equal(1, await OpenPlanCountAsync(aliceId));
        Assert.Equal(1, await OpenPlanCountAsync(bobId));
        Assert.Equal(bobPlan.Id, (await GetCurrentAsync(bob))!.Id);
    }

    [Fact]
    public async Task UserIdInTheRequestBody_IsIgnored()
    {
        var (alice, _) = await SignedInClientAsync();
        var (_, bobId) = await SignedInClientAsync();

        var response = await alice.PostAsJsonAsync(
            "/api/plans",
            new { userId = bobId, focus = "General", trainingDays = TwoDayNames, equipment = Array.Empty<string>() });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(0, await PlanCountAsync(bobId));
    }

    [Fact]
    public async Task SignedOut_Gets401()
    {
        var client = factory.CreateBrowserClientWithLocalDate();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/plans/current")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/plans/next")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/plans", ThreeDays, ApiJson.Options)).StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/plans/regenerate", ThreeDays, ApiJson.Options)).StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12/03/2026")]
    [InlineData("2026-13-01")]
    [InlineData("not a date")]
    public async Task LocalDateHeader_MissingOrMalformed_Returns400(string? value)
    {
        var client = await SignedInClientWithoutLocalDateAsync();

        var response = await SendWithLocalDateAsync(client, HttpMethod.Get, "/api/plans/current", value);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("X-Local-Date", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(-2)]
    [InlineData(2)]
    [InlineData(-30)]
    public async Task LocalDateHeader_MoreThanADayFromTheServer_Returns400(int days)
    {
        var client = await SignedInClientWithoutLocalDateAsync();

        var response = await SendWithLocalDateAsync(client, HttpMethod.Get, "/api/plans/current", Format(factory.Today.AddDays(days)));
        var create = await SendWithLocalDateAsync(client, HttpMethod.Post, "/api/plans", Format(factory.Today.AddDays(days)), ThreeDays);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    public async Task LocalDateHeader_WithinADayOfTheServer_IsAcceptedAsToday(int days)
    {
        var client = await SignedInClientWithoutLocalDateAsync();
        var localToday = factory.Today.AddDays(days);

        var response = await SendWithLocalDateAsync(client, HttpMethod.Post, "/api/plans", Format(localToday), ThreeDays);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(localToday, (await ReadPlanAsync(response)).StartsOn);
    }

    private static string Format(DateOnly date) => Shared.Time.LocalDateHeader.ToHeaderValue(date);

    private async Task<(HttpClient Client, Guid UserId)> SignedInClientAsync()
    {
        var client = factory.CreateBrowserClientWithLocalDate();
        await RegisterAsync(client);
        var me = await client.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me");
        return (client, me!.Id);
    }

    private async Task<HttpClient> SignedInClientWithoutLocalDateAsync()
    {
        var client = factory.CreateBrowserClient();
        await RegisterAsync(client);
        return client;
    }

    private static async Task RegisterAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest { Email = $"user-{Guid.NewGuid():N}@example.test", Password = "correct horse battery" });
        response.EnsureSuccessStatusCode();
    }

    private static async Task<HttpResponseMessage> SendWithLocalDateAsync(
        HttpClient client, HttpMethod method, string url, string? localDate, PlanChoicesRequest? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (localDate is not null)
        {
            request.Headers.Add(Shared.Time.LocalDateHeader.Name, localDate);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: ApiJson.Options);
        }

        return await client.SendAsync(request);
    }

    private static async Task<PlanDto> CreateAsync(HttpClient client, PlanChoicesRequest choices)
    {
        var response = await client.PostAsJsonAsync("/api/plans", choices, ApiJson.Options);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await ReadPlanAsync(response);
    }

    private static async Task<PlanDto> RegenerateAsync(HttpClient client, PlanChoicesRequest choices)
    {
        var response = await client.PostAsJsonAsync("/api/plans/regenerate", choices, ApiJson.Options);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadPlanAsync(response);
    }

    private static Task<PlanDto?> GetCurrentAsync(HttpClient client) => GetPlanOrNullAsync(client, "/api/plans/current");

    private static Task<PlanDto?> GetNextAsync(HttpClient client) => GetPlanOrNullAsync(client, "/api/plans/next");

    private static async Task<PlanDto?> GetPlanOrNullAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadPlanAsync(response);
    }

    private static async Task<PlanDto> ReadPlanAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<PlanDto>(ApiJson.Options))!;

    private async Task<WorkoutPlan> PlanRowAsync(Guid planId)
    {
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            return await db.WorkoutPlans.AsNoTracking().SingleAsync(p => p.Id == planId);
        }
    }

    private async Task<int> OpenPlanCountAsync(Guid userId)
    {
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            return await db.WorkoutPlans.CountAsync(p => p.UserId == userId && p.EndedOn == null);
        }
    }

    private async Task<int> PlanCountAsync(Guid userId)
    {
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            return await db.WorkoutPlans.CountAsync(p => p.UserId == userId);
        }
    }

    /// <summary>
    /// Logs one set directly in the database (the logging endpoint comes in
    /// #20): a session on <paramref name="date"/> for the plan's first day,
    /// with one set of its first exercise. Returns the set's ID.
    /// </summary>
    private async Task<Guid> LogSetAsync(Guid userId, PlanDto plan, DateOnly date)
    {
        var day = plan.Days[0];
        var exercise = day.Exercises[0];
        var now = factory.Clock.GetUtcNow();
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var session = await db.WorkoutSessions.SingleOrDefaultAsync(s => s.UserId == userId && s.Date == date);
            if (session is null)
            {
                session = new WorkoutSession { UserId = userId, Date = date, PlanDayId = day.Id, StartedAt = now };
                db.WorkoutSessions.Add(session);
            }

            var set = new SetLog
            {
                UserId = userId,
                WorkoutSessionId = session.Id,
                ExerciseId = exercise.ExerciseId,
                PlannedExerciseId = exercise.Id,
                SetNumber = 1,
                Reps = exercise.RepsLow,
                CompletedAt = now,
                UpdatedAt = now,
            };
            session.SetLogs.Add(set);
            await db.SaveChangesAsync();
            return set.Id;
        }
    }

    private async Task DeleteSetAsync(Guid setId)
    {
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var set = await db.SetLogs.SingleAsync(l => l.Id == setId);
            set.DeletedAt = factory.Clock.GetUtcNow();
            set.UpdatedAt = set.DeletedAt.Value;
            await db.SaveChangesAsync();
        }
    }

    private async Task<(List<string> Sessions, List<string> Sets)> SnapshotLogsAsync(Guid userId)
    {
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var sessions = await db.WorkoutSessions.AsNoTracking().Where(s => s.UserId == userId).ToListAsync();
            var sets = await db.SetLogs.AsNoTracking().Where(l => l.UserId == userId).ToListAsync();
            return (
                [.. sessions.OrderBy(s => s.Id).Select(s => $"{s.Id}|{s.Date}|{s.PlanDayId}|{s.StartedAt:O}|{s.CompletedAt:O}")],
                [
                    .. sets.OrderBy(l => l.Id).Select(l =>
                        $"{l.Id}|{l.WorkoutSessionId}|{l.ExerciseId}|{l.PlannedExerciseId}|{l.SetNumber}|{l.Reps}|{l.WeightLb}|{l.WasAdjusted}|{l.CompletedAt:O}|{l.UpdatedAt:O}|{l.DeletedAt:O}"),
                ]);
        }
    }
}
