using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.IntegrationTests;

/// <summary>
/// The read-only data behind the "Night gym" Today page (#49), from GET
/// /api/today and GET /api/today/preview/{date}: finished exercises, the
/// finished day and its stats, personal bests, "up next" and the week strip;
/// and GET /api/today/past/{date}, an earlier day looked back at.
/// Sets are inserted straight into the database with their own times, so the
/// tests never move the shared clock.
/// </summary>
public class TodayProgressTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    [Fact]
    public async Task AnExerciseIsDone_AtItsTarget_AndTheDayIsComplete_WhenEveryPlannedSetIsLogged()
    {
        var (client, userId) = await SignedInClientAsync();
        var plan = await CreatePlanAsync(client, PlanFocus.Muscle, DaysFromToday(0, 2, 4));
        var day = plan.Days.Single(d => d.DayOfWeek == factory.Today.DayOfWeek);
        var first = day.Exercises[0];

        // Three of four sets: not done yet.
        await LogSetsAsync(userId, factory.Today, [.. Enumerable.Range(0, 3).Select(i => Set(first, 10, i))]);
        var today = await GetTodayAsync(client);
        Assert.False(today.Exercises[0].IsDone);
        Assert.False(today.IsComplete);
        Assert.Null(today.Finish);

        // The fourth set finishes the exercise, but not the day.
        await LogSetsAsync(userId, factory.Today, Set(first, 10, 3));
        today = await GetTodayAsync(client);
        Assert.True(today.Exercises[0].IsDone);
        Assert.All(today.Exercises.Skip(1), e => Assert.False(e.IsDone));
        Assert.False(today.IsComplete);

        // Every other planned set: the day is complete, with its stats. The
        // last set is logged 31 minutes after the first.
        var rest = day.Exercises.Skip(1).SelectMany(e => Enumerable.Range(0, 4).Select(_ => e)).ToList();
        await LogSetsAsync(userId, factory.Today, [.. rest.Select((e, i) => Set(e, 10, i == rest.Count - 1 ? 31 : 4 + i))]);

        today = await GetTodayAsync(client);
        Assert.True(today.IsComplete);
        Assert.All(today.Exercises, e => Assert.True(e.IsDone));
        var finish = today.Finish!;
        Assert.Equal(20, finish.SetsDone);
        Assert.Equal(31, finish.Minutes);
        var weightedSets = 4 * day.Exercises.Count(e => EquipmentNeeds.UsesWeight(e.Equipment));
        Assert.Equal(weightedSets * 10 * 20m, finish.TotalWeightLb);
        Assert.Empty(finish.PersonalBests);
    }

    [Fact]
    public async Task FinishStats_UseOnlyMyOwnSets_AndPersonalBestsBeatEveryEarlierWorkout()
    {
        var (client, userId) = await SignedInClientAsync();
        var plan = await CreatePlanAsync(client, PlanFocus.General, DaysFromToday(0, 3));
        var day = plan.Days.Single(d => d.DayOfWeek == factory.Today.DayOfWeek);
        var weighted = day.Exercises.Where(e => EquipmentNeeds.UsesWeight(e.Equipment)).Take(2).ToList();
        Assert.Equal(2, weighted.Count);
        var (better, lighter) = (weighted[0], weighted[1]);

        // Earlier workouts: 15 then 25 lb on one exercise, 40 lb on the other.
        await LogSetsAsync(userId, factory.Today.AddDays(-9), Set(better, 10, 0, 15m));
        await LogSetsAsync(userId, factory.Today.AddDays(-2), Set(better, 10, 0, 25m), Set(lighter, 10, 0, 40m));

        // Another user lifted far more, before and today; none of it counts for me.
        var (_, otherId) = await SignedInClientAsync();
        await LogSetsAsync(otherId, factory.Today.AddDays(-1), Set(better, 10, 0, 100m));
        await LogSetsAsync(otherId, factory.Today, Set(better, 10, 0, 200m), Set(lighter, 10, 0, 200m));

        // Today: every planned set; the first exercise at 30 lb, the second at 20.
        var sets = day.Exercises.SelectMany(e => Enumerable.Range(0, e.Sets).Select(_ => e)).Select((e, i) =>
            Set(e, 10, i, e.Id == better.Id ? 30m : 20m)).ToArray();
        await LogSetsAsync(userId, factory.Today, sets);

        var finish = (await GetTodayAsync(client)).Finish!;

        Assert.Equal(sets.Length, finish.SetsDone);
        Assert.Equal(sets.Sum(s => s.Reps * (s.WeightLb ?? 0m)), finish.TotalWeightLb);
        var best = Assert.Single(finish.PersonalBests);
        Assert.Equal(better.ExerciseId, best.ExerciseId);
        Assert.Equal(better.Name, best.Name);
        Assert.Equal(30m, best.WeightLb);
        Assert.Equal(25m, best.PreviousBestLb);
    }

    [Fact]
    public async Task UpNext_IsTheNextTrainingDay_AndComingUpDaysCanBePreviewed()
    {
        var (client, userId) = await SignedInClientAsync();
        var plan = await CreatePlanAsync(client, PlanFocus.Muscle, DaysFromToday(0, 2, 4));
        var nextDate = factory.Today.AddDays(2);
        var nextDay = plan.Days.Single(d => d.DayOfWeek == nextDate.DayOfWeek);
        var weighted = nextDay.Exercises.First(e => EquipmentNeeds.UsesWeight(e.Equipment));
        await LogSetsAsync(userId, factory.Today.AddDays(-3), Set(weighted, 12, 0, 22.5m));

        var upNext = (await GetTodayAsync(client)).UpNext!;

        Assert.Equal(nextDate, upNext.Date);
        Assert.Equal(nextDay.Name, upNext.Name);
        Assert.Equal(5, upNext.ExerciseCount);
        Assert.Equal(20, upNext.SetsTotal);
        Assert.Equal(45, upNext.EstimatedMinutes);
        Assert.Equal(nextDay.Exercises.Select(e => e.Name), upNext.Exercises.Select(e => e.Name));
        Assert.All(upNext.Exercises, e => Assert.Equal((4, 8, 12), (e.Sets, e.MinReps, e.MaxReps)));
        Assert.Equal(22.5m, upNext.Exercises.Single(e => e.Name == weighted.Name).WeightLb);

        // The preview of that day is the same; a rest day has none.
        var preview = await client.GetFromJsonAsync<DayPreviewDto>(PreviewUrl(nextDate), ApiJson.Options);
        Assert.Equivalent(upNext, preview);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(PreviewUrl(factory.Today.AddDays(1)))).StatusCode);

        // Only the coming week can be previewed.
        foreach (var offset in new[] { 0, -1, 8 })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(PreviewUrl(factory.Today.AddDays(offset)))).StatusCode);
        }

        // Another user with no plan never sees mine.
        var (other, _) = await SignedInClientAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(PreviewUrl(nextDate))).StatusCode);
    }

    [Fact]
    public async Task OnARestDay_UpNextIsTheNextTrainingDay()
    {
        var (client, _) = await SignedInClientAsync();
        await CreatePlanAsync(client, PlanFocus.General, DaysFromToday(2, 4));

        var today = await GetTodayAsync(client);

        Assert.True(today.IsRestDay);
        Assert.False(today.IsComplete);
        Assert.Null(today.Finish);
        Assert.Equal(factory.Today.AddDays(2), today.UpNext!.Date);
        Assert.Equal(new NextTrainingDayDto(today.UpNext.Date, today.UpNext.Name), today.NextTrainingDay);
    }

    [Fact]
    public async Task WeekStrip_RunsMondayToSunday_MarkingDoneMissedTodayComingUpAndRest()
    {
        var (client, userId) = await SignedInClientAsync();
        var restWeekday = factory.Today.AddDays(1).DayOfWeek;
        var trainingDays = Enum.GetValues<DayOfWeek>().Where(d => d != restWeekday).Take(6).ToArray();
        var plan = await CreatePlanAsync(client, PlanFocus.General, trainingDays);
        await StartPlanEarlierAsync(plan.Id, factory.Today.AddDays(-14));

        // I trained on the first earlier day of this week; another user trained on every earlier day.
        var monday = factory.Today.AddDays(-(((int)factory.Today.DayOfWeek + 6) % 7));
        var earlier = Enumerable.Range(0, 7).Select(monday.AddDays).Where(d => d < factory.Today).ToList();
        var anyExercise = plan.Days[0].Exercises[0];
        if (earlier.Count > 0)
        {
            await LogSetsAsync(userId, earlier[0], Set(anyExercise, 10, 0));
        }

        var (_, otherId) = await SignedInClientAsync();
        foreach (var date in earlier)
        {
            await LogSetsAsync(otherId, date, Set(anyExercise, 10, 0));
        }

        var week = (await GetTodayAsync(client)).Week;

        Assert.Equal(Enumerable.Range(0, 7).Select(monday.AddDays), week.Select(d => d.Date));
        foreach (var day in week)
        {
            var training = day.Date.DayOfWeek != restWeekday;
            var expected = day.Date == factory.Today ? WeekDayStatus.Today
                : day.Date < factory.Today ? (day.Date == earlier[0] ? WeekDayStatus.Done : training ? WeekDayStatus.Missed : WeekDayStatus.Rest)
                : training ? WeekDayStatus.Upcoming : WeekDayStatus.Rest;
            Assert.Equal(expected, day.Status);
            Assert.Equal(training ? plan.Days.Single(d => d.DayOfWeek == day.Date.DayOfWeek).Name : null, day.Name);
        }
    }

    [Fact]
    public async Task APastDay_ShowsTheSetsILogged_InPlanOrder_WithItsStatsAndPersonalBests()
    {
        var (client, userId) = await SignedInClientAsync();
        var plan = await CreatePlanAsync(client, PlanFocus.General, DaysFromToday(-2, 0));
        await StartPlanEarlierAsync(plan.Id, factory.Today.AddDays(-14));
        var date = factory.Today.AddDays(-2);
        var day = plan.Days.Single(d => d.DayOfWeek == date.DayOfWeek);
        var weighted = day.Exercises.Where(e => EquipmentNeeds.UsesWeight(e.Equipment)).Take(2).ToList();
        Assert.Equal(2, weighted.Count);
        var (first, second) = (weighted[0], weighted[1]);

        // A week earlier: 25 lb on the first exercise.
        await LogSetsAsync(userId, factory.Today.AddDays(-9), Set(first, 10, 0, 25m));

        // That day: the second exercise was started first; the first beat 25 lb.
        await LogSetsAsync(userId, date, Set(second, 10, 0, 20m), Set(second, 8, 3, 20m), Set(first, 10, 6, 30m), Set(first, 10, 31, 30m));

        // Another user's sets that day never show.
        var (_, otherId) = await SignedInClientAsync();
        await LogSetsAsync(otherId, date, Set(first, 10, 0, 200m));

        var past = await GetPastAsync(client, date);

        Assert.Equal(date, past.Date);
        Assert.Equal(WeekDayStatus.Done, past.Status);
        Assert.Equal(day.Name, past.Name);
        Assert.Equal(day.Exercises.Sum(e => e.Sets), past.SetsPlanned);
        Assert.Equal([first.Name, second.Name], past.Exercises.Select(e => e.Name));
        Assert.Equal([(1, 10, 30m), (2, 10, 30m)], past.Exercises[0].Sets.Select(s => (s.SetNumber, s.Reps, s.WeightLb!.Value)));
        Assert.Equal([(1, 10), (2, 8)], past.Exercises[1].Sets.Select(s => (s.SetNumber, s.Reps)));
        Assert.True(past.Exercises[0].IsPersonalBest);
        Assert.False(past.Exercises[1].IsPersonalBest);
        var stats = past.Stats!;
        Assert.Equal(4, stats.SetsDone);
        Assert.Equal((10 * 20m) + (8 * 20m) + (2 * 10 * 30m), stats.TotalWeightLb);
        Assert.Equal(31, stats.Minutes);
        Assert.Equal(25m, Assert.Single(stats.PersonalBests).PreviousBestLb);
    }

    [Fact]
    public async Task APastDay_WithNoSets_IsMissedOrRest_AndOnlyEarlierDaysCanBeLookedAt()
    {
        var (client, _) = await SignedInClientAsync();
        var plan = await CreatePlanAsync(client, PlanFocus.General, DaysFromToday(-2, 0));
        await StartPlanEarlierAsync(plan.Id, factory.Today.AddDays(-14));
        var missedDate = factory.Today.AddDays(-2);

        var missed = await GetPastAsync(client, missedDate);
        Assert.Equal(WeekDayStatus.Missed, missed.Status);
        Assert.Equal(plan.Days.Single(d => d.DayOfWeek == missedDate.DayOfWeek).Name, missed.Name);
        Assert.Empty(missed.Exercises);
        Assert.Null(missed.Stats);

        var rest = await GetPastAsync(client, factory.Today.AddDays(-1));
        Assert.Equal(WeekDayStatus.Rest, rest.Status);
        Assert.Equal(0, rest.SetsPlanned);

        foreach (var offset in new[] { 0, 1 })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(PastUrl(factory.Today.AddDays(offset)))).StatusCode);
        }

        // Signed out, nothing.
        var anonymous = factory.CreateBrowserClientWithLocalDate();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(PastUrl(missedDate))).StatusCode);
    }

    // Helpers

    private sealed record LoggedSet(Guid ExerciseId, Guid PlannedExerciseId, int Reps, decimal? WeightLb, double Minutes);

    /// <summary>A set of a planned exercise, logged <paramref name="minutes"/> after the first; 20 lb unless it lifts no weight.</summary>
    private static LoggedSet Set(PlannedExerciseDto exercise, int reps, double minutes, decimal? weightLb = null) =>
        new(exercise.ExerciseId, exercise.Id, reps, EquipmentNeeds.UsesWeight(exercise.Equipment) ? weightLb ?? 20m : null, minutes);

    private static string PreviewUrl(DateOnly date) =>
        string.Create(CultureInfo.InvariantCulture, $"/api/today/preview/{date:yyyy-MM-dd}");

    private static string PastUrl(DateOnly date) =>
        string.Create(CultureInfo.InvariantCulture, $"/api/today/past/{date:yyyy-MM-dd}");

    private static async Task<PastDayDto> GetPastAsync(HttpClient client, DateOnly date)
    {
        var response = await client.GetAsync(PastUrl(date));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PastDayDto>(ApiJson.Options))!;
    }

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

    private static async Task<TodayDto> GetTodayAsync(HttpClient client)
    {
        var response = await client.GetAsync("/api/today");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TodayDto>(ApiJson.Options))!;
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
