using System.Net;
using System.Net.Http.Json;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.IntegrationTests;

public class SetSyncTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    [Fact]
    public async Task TwoDevices_ShareTheDaysWorkout_AndTheNewestSaveWins()
    {
        var (phone, today, exercise) = await TrainingTodayAsync();
        var first = Save(today, exercise, 10, -60);
        var second = Save(today, exercise, 9, -50);

        Assert.Equal(SyncStatus.Saved, await SyncAsync(phone, first));
        Assert.Equal(SyncStatus.Saved, await SyncAsync(phone, second));
        Assert.Equal(SyncStatus.Ignored, await SyncAsync(phone, first));
        var edit = first with { Reps = 6, UpdatedAt = first.UpdatedAt.AddMinutes(20) };
        Assert.Equal(SyncStatus.Saved, await SyncAsync(phone, edit));
        Assert.Equal(SyncStatus.Ignored, await SyncAsync(phone, first with { Reps = 12 }));

        var sets = (await TodayAsync(phone)).Exercises[0].LoggedSets;
        Assert.Equal([(1, 6), (2, 9)], sets.Select(s => (s.SetNumber, s.Reps)));

        var delete = edit with { DeletedAt = edit.UpdatedAt.AddMinutes(1), UpdatedAt = edit.UpdatedAt.AddMinutes(1) };
        Assert.Equal(SyncStatus.Saved, await SyncAsync(phone, delete));
        Assert.Equal(SyncStatus.Ignored, await SyncAsync(phone, edit));
        Assert.Single((await TodayAsync(phone)).Exercises[0].LoggedSets);
    }

    [Fact]
    public async Task AUserCannotSyncIntoAnotherUsersSetsOrPlan()
    {
        var (owner, today, exercise) = await TrainingTodayAsync();
        var (other, otherToday, _) = await TrainingTodayAsync();
        var set = Save(today, exercise, 10, -60);
        await SyncAsync(owner, set);

        Assert.Equal(SyncStatus.Rejected, await SyncAsync(other, set with { Reps = 1, UpdatedAt = DateTimeOffset.UtcNow }));
        Assert.Equal(SyncStatus.Rejected, await SyncAsync(other, Save(today, exercise, 10, -30)));

        Assert.Equal(10, Assert.Single((await TodayAsync(owner)).Exercises[0].LoggedSets).Reps);
        Assert.Empty((await TodayAsync(other)).Exercises.SelectMany(e => e.LoggedSets));
        Assert.Equal(otherToday.Date, today.Date);
    }

    [Fact]
    public async Task SignedOut_CannotSync()
    {
        var response = await factory.CreateBrowserClientWithLocalDate()
            .PostAsJsonAsync("/api/sync/sets", new SyncSetsRequest([]), ApiJson.Options);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // A weight is sent only for exercises that lift one.
    private static SyncSetDto Save(TodayDto today, TodayExerciseDto exercise, int reps, int minutes)
    {
        var at = DateTimeOffset.UtcNow.AddMinutes(minutes);
        decimal? weight = EquipmentNeeds.UsesWeight(exercise.Equipment) ? 20 : null;
        return new SyncSetDto(Guid.NewGuid(), today.Date, exercise.PlannedExerciseId, reps, weight, at, at, null);
    }

    private static async Task<SyncStatus> SyncAsync(HttpClient client, SyncSetDto set)
    {
        var response = await client.PostAsJsonAsync("/api/sync/sets", new SyncSetsRequest([set]), ApiJson.Options);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<SyncSetsResponse>(ApiJson.Options);
        return Assert.Single(body!.Results).Status;
    }

    private static async Task<TodayDto> TodayAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<TodayDto>("/api/today", ApiJson.Options))!;

    private async Task<(HttpClient Client, TodayDto Today, TodayExerciseDto Exercise)> TrainingTodayAsync()
    {
        var client = factory.CreateBrowserClientWithLocalDate();
        (await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest { Email = $"user-{Guid.NewGuid():N}@example.test", Password = "correct horse battery" }))
            .EnsureSuccessStatusCode();
        var day = DateTime.Today.DayOfWeek;
        (await client.PostAsJsonAsync(
            "/api/plans",
            new PlanChoicesRequest(PlanFocus.Muscle, [day, (DayOfWeek)(((int)day + 2) % 7)], [Equipment.Dumbbell]),
            ApiJson.Options)).EnsureSuccessStatusCode();
        var today = await TodayAsync(client);
        return (client, today, today.Exercises[0]);
    }
}
