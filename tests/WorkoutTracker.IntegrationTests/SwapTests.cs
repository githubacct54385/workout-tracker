using System.Net;
using System.Net.Http.Json;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.IntegrationTests;

/// <summary>Swapping an exercise for today only (#64).</summary>
public class SwapTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    [Fact]
    public async Task Swap_ChangesTodayOnly_AndSetsAreLoggedAsTheNewExercise()
    {
        var client = await UserWithPlanAsync();
        var original = (await TodayAsync(client)).Exercises[0];
        var options = await OptionsAsync(client, original.PlannedExerciseId);
        var pick = options[0];
        Assert.DoesNotContain(options, o => o.ExerciseId == original.ExerciseId || o.IsPlanned);

        await SwapAsync(client, original.PlannedExerciseId, pick.ExerciseId);

        var swapped = (await TodayAsync(client)).Exercises[0];
        Assert.Equal(pick.Name, swapped.Name);
        Assert.Equal(original.MainMuscle, swapped.MainMuscle);
        Assert.Equal(original.Sets, swapped.Sets);

        // A set that doesn't name the exercise is still recorded as the swapped one.
        var log = await client.PostAsJsonAsync(
            "/api/sets", new LogSetRequest(Guid.NewGuid(), original.PlannedExerciseId, 10, Weight(swapped)), ApiJson.Options);
        Assert.Equal(HttpStatusCode.Created, log.StatusCode);
        Assert.Equal(pick.ExerciseId, (await log.Content.ReadFromJsonAsync<SetLogDto>(ApiJson.Options))!.ExerciseId);

        // The plan itself still has the original.
        var plan = await client.GetFromJsonAsync<PlanDto>("/api/plans/current", ApiJson.Options);
        Assert.Contains(plan!.Days.SelectMany(d => d.Exercises), e => e.Id == original.PlannedExerciseId && e.Name == original.Name);
    }

    [Fact]
    public async Task SwapAfterASet_KeepsIt_AndLeavesTheRest_AndCanBeSwappedBack()
    {
        var client = await UserWithPlanAsync();
        var before = await TodayAsync(client);
        var original = before.Exercises[0];
        await client.PostAsJsonAsync(
            "/api/sets",
            new LogSetRequest(Guid.NewGuid(), original.PlannedExerciseId, 10, Weight(original), original.ExerciseId),
            ApiJson.Options);
        var pick = (await OptionsAsync(client, original.PlannedExerciseId))[0];

        await SwapAsync(client, original.PlannedExerciseId, pick.ExerciseId);

        var today = await TodayAsync(client);
        var swapped = today.Exercises[0];
        Assert.Equal(original.Sets - 1, swapped.Sets);
        Assert.Equal(1, swapped.EarlierSets);
        Assert.Equal(original.Name, swapped.EarlierName);
        Assert.Empty(swapped.LoggedSets);
        Assert.Equal(before.SetsTotal, today.SetsTotal);
        Assert.Equal(1, today.SetsDone);

        var back = await OptionsAsync(client, original.PlannedExerciseId);
        Assert.True(back[0].IsPlanned);
        await SwapAsync(client, original.PlannedExerciseId, original.ExerciseId);
        var restored = (await TodayAsync(client)).Exercises[0];
        Assert.Equal(original.Name, restored.Name);
        Assert.Single(restored.LoggedSets);
        Assert.Equal(original.Sets, restored.Sets);
    }

    [Fact]
    public async Task OfflineSet_KeepsTheExerciseItWasDoneWith_AndAnUnrelatedOneIsRefused()
    {
        var client = await UserWithPlanAsync();
        var today = await TodayAsync(client);
        var first = today.Exercises[0];
        var pick = (await OptionsAsync(client, first.PlannedExerciseId))[0];
        var unrelated = today.Exercises.First(e => e.MainMuscle != first.MainMuscle);
        var at = factory.Clock.GetUtcNow();
        decimal? weight = EquipmentNeeds.UsesWeight(pick.Equipment) ? 20m : null;
        SyncSetDto Set(Guid exercise) =>
            new(Guid.NewGuid(), today.Date, first.PlannedExerciseId, 10, weight, at, at, null, exercise);

        var response = await client.PostAsJsonAsync(
            "/api/sync/sets", new SyncSetsRequest([Set(pick.ExerciseId), Set(unrelated.ExerciseId)]), ApiJson.Options);

        var results = (await response.Content.ReadFromJsonAsync<SyncSetsResponse>(ApiJson.Options))!.Results;
        Assert.Equal([SyncStatus.Saved, SyncStatus.Rejected], results.Select(r => r.Status));
    }

    [Fact]
    public async Task OnlyTheOwner_CanSeeChoicesOrSwap_AndOnlyToAChoice()
    {
        var mine = await UserWithPlanAsync();
        var theirs = await UserWithPlanAsync();
        var exercise = (await TodayAsync(mine)).Exercises[0];
        var pick = (await OptionsAsync(mine, exercise.PlannedExerciseId))[0];
        var url = $"/api/today/exercises/{exercise.PlannedExerciseId}";

        Assert.Equal(HttpStatusCode.NotFound, (await theirs.GetAsync($"{url}/swaps")).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await theirs.PutAsJsonAsync($"{url}/swap", new SwapExerciseRequest(pick.ExerciseId), ApiJson.Options)).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await mine.PutAsJsonAsync($"{url}/swap", new SwapExerciseRequest(Guid.NewGuid()), ApiJson.Options)).StatusCode);
        Assert.Equal(exercise.Name, (await TodayAsync(mine)).Exercises[0].Name);
    }

    private static decimal? Weight(TodayExerciseDto exercise) =>
        EquipmentNeeds.UsesWeight(exercise.Equipment) ? 20m : null;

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

    private static async Task<TodayDto> TodayAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<TodayDto>("/api/today", ApiJson.Options))!;

    private static async Task<List<SwapOptionDto>> OptionsAsync(HttpClient client, Guid plannedExerciseId) =>
        (await client.GetFromJsonAsync<List<SwapOptionDto>>(
            $"/api/today/exercises/{plannedExerciseId}/swaps", ApiJson.Options))!;

    private static async Task SwapAsync(HttpClient client, Guid plannedExerciseId, Guid exerciseId)
    {
        var response = await client.PutAsJsonAsync(
            $"/api/today/exercises/{plannedExerciseId}/swap", new SwapExerciseRequest(exerciseId), ApiJson.Options);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
