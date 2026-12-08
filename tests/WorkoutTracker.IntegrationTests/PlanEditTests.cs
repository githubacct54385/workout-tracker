using System.Net;
using System.Net.Http.Json;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.IntegrationTests;

/// <summary>Adding and removing plan exercises, and swapping from now on (#64).</summary>
public class PlanEditTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    [Fact]
    public async Task AddAndRemove_WithNothingLogged_ChangeTodayAndTheTimeEstimate()
    {
        var client = await UserWithPlanAsync();
        var plan = await CurrentAsync(client);
        var day = TodayIn(plan);
        var pick = (await AddableAsync(client, day.Id))[0];

        var added = await ReadPlanAsync(await AddAsync(client, day.Id, pick.ExerciseId));

        var longer = TodayIn(added);
        Assert.Equal(factory.Today, added.StartsOn);
        Assert.Equal(pick.ExerciseId, longer.Exercises[^1].ExerciseId);
        Assert.True(longer.EstimatedMinutes > day.EstimatedMinutes);
        Assert.Equal(longer.Exercises.Count, (await TodayAsync(client)).ExerciseCount);

        var removed = await ReadPlanAsync(await client.DeleteAsync($"/api/plans/exercises/{longer.Exercises[0].Id}"));

        var shorter = TodayIn(removed);
        Assert.Equal(day.Exercises.Count, shorter.Exercises.Count);
        Assert.Equal(Enumerable.Range(1, shorter.Exercises.Count), shorter.Exercises.Select(e => e.Order));
        Assert.DoesNotContain(shorter.Exercises, e => e.ExerciseId == day.Exercises[0].ExerciseId);
    }

    [Fact]
    public async Task RemoveAfterASet_KeepsTodayAndTheSet_AndStartsTomorrow()
    {
        var client = await UserWithPlanAsync();
        var before = await TodayAsync(client);
        var first = before.Exercises[0];
        await LogAsync(client, first);

        var edited = await ReadPlanAsync(
            await client.DeleteAsync($"/api/plans/exercises/{first.PlannedExerciseId}"));

        Assert.Equal(factory.Today.AddDays(1), edited.StartsOn);
        var today = await TodayAsync(client);
        Assert.Equal(before.ExerciseCount, today.ExerciseCount);
        Assert.Equal(first.PlannedExerciseId, today.Exercises[0].PlannedExerciseId);
        Assert.Single(today.Exercises[0].LoggedSets);
        var next = await client.GetFromJsonAsync<PlanDto>("/api/plans/next", ApiJson.Options);
        Assert.Equal(edited.Id, next!.Id);
    }

    [Fact]
    public async Task SwapFromNowOn_BeforeAnySet_ChangesThePlan_AndKeepsOtherSwapsForToday()
    {
        var client = await UserWithPlanAsync();
        var today = await TodayAsync(client);
        var first = today.Exercises[0];
        var other = today.Exercises.First(e => e.MainMuscle != first.MainMuscle);
        var otherPick = (await OptionsAsync(client, other.PlannedExerciseId))[0];
        await SwapAsync(client, other.PlannedExerciseId, otherPick.ExerciseId, fromNowOn: false);
        var pick = (await OptionsAsync(client, first.PlannedExerciseId))[0];

        await SwapAsync(client, first.PlannedExerciseId, pick.ExerciseId, fromNowOn: true);

        var after = await TodayAsync(client);
        Assert.Equal(pick.ExerciseId, after.Exercises[0].ExerciseId);
        Assert.Equal(first.Sets, after.Exercises[0].Sets);
        Assert.Contains(after.Exercises, e => e.ExerciseId == otherPick.ExerciseId);
        var planned = TodayIn(await CurrentAsync(client)).Exercises;
        Assert.Equal(pick.ExerciseId, planned[0].ExerciseId);
        Assert.Contains(planned, e => e.ExerciseId == other.ExerciseId);
    }

    [Fact]
    public async Task SwapFromNowOn_AfterASet_KeepsIt_AndCanBeChangedAgain()
    {
        var client = await UserWithPlanAsync();
        var first = (await TodayAsync(client)).Exercises[0];
        await LogAsync(client, first);
        var pick = (await OptionsAsync(client, first.PlannedExerciseId))[0];

        await SwapAsync(client, first.PlannedExerciseId, pick.ExerciseId, fromNowOn: true);

        var today = (await TodayAsync(client)).Exercises[0];
        Assert.Equal(pick.ExerciseId, today.ExerciseId);
        Assert.Equal(1, today.EarlierSets);
        Assert.Equal(pick.ExerciseId, TodayIn(await NextAsync(client)).Exercises[0].ExerciseId);

        // Changing their mind goes back to the original, today and from now on.
        await SwapAsync(client, first.PlannedExerciseId, first.ExerciseId, fromNowOn: true);
        Assert.Equal(first.ExerciseId, (await TodayAsync(client)).Exercises[0].ExerciseId);
        Assert.Equal(first.ExerciseId, TodayIn(await NextAsync(client)).Exercises[0].ExerciseId);
    }

    [Fact]
    public async Task Edits_LeavePastWorkoutsAsTheyWere()
    {
        var client = await UserWithPlanAsync();
        var first = (await TodayAsync(client)).Exercises[0];
        await LogAsync(client, first);
        var date = factory.Today;
        factory.Clock.Advance(TimeSpan.FromDays(7));
        var past = await client.GetStringAsync($"/api/today/past/{date:yyyy-MM-dd}");
        var day = TodayIn(await CurrentAsync(client));

        var removed = await client.DeleteAsync($"/api/plans/exercises/{day.Exercises[0].Id}");

        removed.EnsureSuccessStatusCode();
        Assert.Equal(past, await client.GetStringAsync($"/api/today/past/{date:yyyy-MM-dd}"));
    }

    [Fact]
    public async Task TheLastExerciseOfADay_CannotBeRemoved()
    {
        var client = await UserWithPlanAsync();
        var day = TodayIn(await CurrentAsync(client));
        while (day.Exercises.Count > 1)
        {
            day = TodayIn(await ReadPlanAsync(await client.DeleteAsync($"/api/plans/exercises/{day.Exercises[0].Id}")));
        }

        var response = await client.DeleteAsync($"/api/plans/exercises/{day.Exercises[0].Id}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task OnlyTheOwner_CanEditAPlan()
    {
        var mine = await UserWithPlanAsync();
        var theirs = await UserWithPlanAsync();
        var plan = await CurrentAsync(mine);
        var day = TodayIn(plan);
        var pick = (await AddableAsync(mine, day.Id))[0];

        Assert.Equal(HttpStatusCode.NotFound, (await theirs.GetAsync($"/api/plans/days/{day.Id}/exercise-options")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AddAsync(theirs, day.Id, pick.ExerciseId)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await theirs.DeleteAsync($"/api/plans/exercises/{day.Exercises[0].Id}")).StatusCode);
        Assert.Equal(plan.Id, (await CurrentAsync(mine)).Id);
    }

    private PlanDayDto TodayIn(PlanDto plan) => plan.Days.Single(d => d.DayOfWeek == factory.Today.DayOfWeek);

    private async Task<HttpClient> UserWithPlanAsync()
    {
        var client = factory.CreateBrowserClientWithLocalDate();
        var registered = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest { Email = $"user-{Guid.NewGuid():N}@example.test", Password = "correct horse battery" });
        registered.EnsureSuccessStatusCode();
        DayOfWeek[] days = [factory.Today.DayOfWeek, factory.Today.AddDays(3).DayOfWeek];
        var created = await client.PostAsJsonAsync(
            "/api/plans", new PlanChoicesRequest(PlanFocus.Muscle, days, [Equipment.Dumbbell]), ApiJson.Options);
        created.EnsureSuccessStatusCode();
        return client;
    }

    private static async Task LogAsync(HttpClient client, TodayExerciseDto exercise)
    {
        decimal? weight = EquipmentNeeds.UsesWeight(exercise.Equipment) ? 20m : null;
        var response = await client.PostAsJsonAsync(
            "/api/sets", new LogSetRequest(Guid.NewGuid(), exercise.PlannedExerciseId, 10, weight), ApiJson.Options);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static async Task<TodayDto> TodayAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<TodayDto>("/api/today", ApiJson.Options))!;

    private static async Task<PlanDto> CurrentAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<PlanDto>("/api/plans/current", ApiJson.Options))!;

    private static async Task<PlanDto> NextAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<PlanDto>("/api/plans/next", ApiJson.Options))!;

    private static async Task<PlanDto> ReadPlanAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PlanDto>(ApiJson.Options))!;
    }

    private static async Task<List<AddableExerciseDto>> AddableAsync(HttpClient client, Guid dayId) =>
        (await client.GetFromJsonAsync<List<AddableExerciseDto>>(
            $"/api/plans/days/{dayId}/exercise-options", ApiJson.Options))!;

    private static Task<HttpResponseMessage> AddAsync(HttpClient client, Guid dayId, Guid exerciseId) =>
        client.PostAsJsonAsync($"/api/plans/days/{dayId}/exercises", new AddExerciseRequest(exerciseId), ApiJson.Options);

    private static async Task<List<SwapOptionDto>> OptionsAsync(HttpClient client, Guid plannedExerciseId) =>
        (await client.GetFromJsonAsync<List<SwapOptionDto>>(
            $"/api/today/exercises/{plannedExerciseId}/swaps", ApiJson.Options))!;

    private static async Task SwapAsync(HttpClient client, Guid plannedExerciseId, Guid exerciseId, bool fromNowOn)
    {
        var response = await client.PutAsJsonAsync(
            $"/api/today/exercises/{plannedExerciseId}/swap",
            new SwapExerciseRequest(exerciseId, fromNowOn),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
