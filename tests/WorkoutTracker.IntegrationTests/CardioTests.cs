using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.IntegrationTests;

/// <summary>/api/cardio (#22), and cardio in the streak, history and past days.</summary>
public class CardioTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    [Fact]
    public async Task Cardio_CanBeLoggedChangedAndDeleted_AndLoggingTwiceIsSafe()
    {
        var client = await SignedInClientAsync();
        var request = new CardioRequest(Guid.NewGuid(), factory.Today, CardioType.Running, 30, 3.1m);

        Assert.Equal(HttpStatusCode.Created, (await PostAsync(client, request)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, request)).StatusCode);
        Assert.Equal(30, Assert.Single(await ListAsync(client)).DurationMinutes);

        var edit = await client.PutAsJsonAsync(
            $"/api/cardio/{request.Id}", request with { Type = CardioType.Walking, DurationMinutes = 45, DistanceMiles = null }, ApiJson.Options);
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        var entry = Assert.Single(await ListAsync(client));
        Assert.Equal((CardioType.Walking, 45, null), (entry.Type, entry.DurationMinutes, entry.DistanceMiles));

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/cardio/{request.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/cardio/{request.Id}")).StatusCode);
        Assert.Empty(await ListAsync(client));
    }

    [Theory]
    [InlineData(0, 1.0, 0)]
    [InlineData(1441, 1.0, 0)]
    [InlineData(30, -1.0, 0)]
    [InlineData(30, 1.0, 1)]
    public async Task Cardio_RefusesBadValues(int minutes, double miles, int daysAhead)
    {
        var client = await SignedInClientAsync();

        var response = await PostAsync(
            client, new CardioRequest(Guid.NewGuid(), factory.Today.AddDays(daysAhead), CardioType.Cycling, minutes, (decimal)miles));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await ListAsync(client));
    }

    [Fact]
    public async Task Cardio_IsPrivate()
    {
        var mine = await SignedInClientAsync();
        var theirs = await SignedInClientAsync();
        var request = new CardioRequest(Guid.NewGuid(), factory.Today, CardioType.Running, 20, null);
        await PostAsync(mine, request);

        Assert.Empty(await ListAsync(theirs));
        Assert.Equal(HttpStatusCode.Conflict, (await PostAsync(theirs, request)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await theirs.PutAsJsonAsync($"/api/cardio/{request.Id}", request, ApiJson.Options)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await theirs.DeleteAsync($"/api/cardio/{request.Id}")).StatusCode);
        Assert.Single(await ListAsync(mine));
        var anonymous = factory.CreateBrowserClientWithLocalDate();
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostAsync(anonymous, request)).StatusCode);
    }

    [Fact]
    public async Task Cardio_CountsTowardTheStreak_AndShowsInHistoryAndPastDays()
    {
        var client = await SignedInClientAsync();
        var yesterday = factory.Today.AddDays(-1);
        await PostAsync(client, new CardioRequest(Guid.NewGuid(), yesterday, CardioType.Walking, 25, null));
        await PostAsync(client, new CardioRequest(Guid.NewGuid(), factory.Today, CardioType.Running, 30, 3m));

        Assert.Equal(2, (await client.GetFromJsonAsync<StreakDto>("/api/history/streak", ApiJson.Options))!.Days);
        var history = (await client.GetFromJsonAsync<HistoryPageDto>("/api/history", ApiJson.Options))!;
        Assert.Equal([factory.Today, yesterday], history.Workouts.Select(w => w.Date));
        Assert.Equal(("Cardio", 0, 1), (history.Workouts[1].Name, history.Workouts[1].Sets, history.Workouts[1].Cardio.Count));
        var past = (await client.GetFromJsonAsync<PastDayDto>(
            string.Create(CultureInfo.InvariantCulture, $"/api/today/past/{yesterday:yyyy-MM-dd}"), ApiJson.Options))!;
        Assert.Equal((WeekDayStatus.Done, "Cardio"), (past.Status, past.Name));
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, CardioRequest request) =>
        client.PostAsJsonAsync("/api/cardio", request, ApiJson.Options);

    private async Task<List<CardioEntryDto>> ListAsync(HttpClient client)
    {
        var url = string.Create(CultureInfo.InvariantCulture, $"/api/cardio?from={factory.Today:yyyy-MM-dd}&to={factory.Today:yyyy-MM-dd}");
        return (await client.GetFromJsonAsync<List<CardioEntryDto>>(url, ApiJson.Options))!;
    }

    private async Task<HttpClient> SignedInClientAsync()
    {
        var client = factory.CreateBrowserClientWithLocalDate();
        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest { Email = $"user-{Guid.NewGuid():N}@example.test", Password = "correct horse battery" });
        response.EnsureSuccessStatusCode();
        return client;
    }
}
