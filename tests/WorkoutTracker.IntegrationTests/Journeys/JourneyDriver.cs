using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.IntegrationTests.Journeys;

/// <summary>
/// One user of the journey: a cookie-keeping client on the real app, with a
/// method for each API call the journey makes. Steps read like what the user
/// does, and the HTTP details live here.
/// </summary>
/// <remarks>
/// The calls for features that are not built yet (#18, #19, #20) use the
/// shape their issues describe and plain JSON, so this file compiles today.
/// The PR that builds each feature fixes the routes and field names here if
/// they turn out different.
/// </remarks>
internal sealed class JourneyDriver(HttpClient client, string email)
{
    public const string Password = "correct horse battery";

    /// <summary>The header the browser uses to send its local date (#18).</summary>
    public const string LocalDateHeader = "X-Local-Date";

    public string Email { get; } = email;

    // Account

    public async Task SignUpAsync()
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { Email = Email, Password = Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    public async Task LogInAsync()
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = Email, Password = Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    public async Task LogOutAsync()
    {
        var response = await client.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    public async Task<HttpStatusCode> GetMeStatusAsync() => (await client.GetAsync("/api/auth/me")).StatusCode;

    // Settings

    public async Task<UserSettingsDto> GetSettingsAsync()
    {
        var response = await client.GetAsync("/api/settings");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<UserSettingsDto>())!;
    }

    public async Task<HttpStatusCode> GetSettingsStatusAsync() => (await client.GetAsync("/api/settings")).StatusCode;

    public async Task PutSettingsAsync(UserSettingsDto settings)
    {
        var response = await client.PutAsJsonAsync("/api/settings", settings);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // Time (#18)

    /// <summary>
    /// Moves the user to a moment in the journey: the browser sends that local
    /// date, and the app's clock is moved there too (see <c>moveClock</c>).
    /// </summary>
    public void GoTo(DateTimeOffset moment, Action<DateTimeOffset>? moveClock)
    {
        moveClock?.Invoke(moment);
        client.DefaultRequestHeaders.Remove(LocalDateHeader);
        client.DefaultRequestHeaders.Add(
            LocalDateHeader, DateOnly.FromDateTime(moment.DateTime).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    }

    // Plans (#18): POST /api/plans, POST /api/plans/regenerate, GET /api/plans/current

    public Task<JsonElement> CreatePlanAsync(object choices) => PostJsonAsync("/api/plans", choices);

    public Task<JsonElement> RegeneratePlanAsync(object choices) => PostJsonAsync("/api/plans/regenerate", choices);

    public Task<JsonElement> GetCurrentPlanAsync() => GetJsonAsync("/api/plans/current");

    public async Task<HttpStatusCode> GetCurrentPlanStatusAsync() => (await client.GetAsync("/api/plans/current")).StatusCode;

    // Today's workout (#19): GET /api/today

    public Task<JsonElement> GetTodayAsync() => GetJsonAsync("/api/today");

    // Set logging (#20): POST /api/sets, PUT /api/sets/{id}

    /// <summary>Logs one set. The set's ID is made on the client (#20, for offline sync later).</summary>
    public async Task<Guid> LogSetAsync(Guid plannedExerciseId, int reps, decimal weightLb)
    {
        var id = Guid.NewGuid();
        await PostJsonAsync("/api/sets", new { id, plannedExerciseId, reps, weightLb });
        return id;
    }

    public async Task<HttpStatusCode> EditSetStatusAsync(Guid setId, int reps, decimal weightLb) =>
        (await client.PutAsJsonAsync($"/api/sets/{setId}", new { reps, weightLb })).StatusCode;

    private async Task<JsonElement> GetJsonAsync(string path)
    {
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<JsonElement> PostJsonAsync(string path, object body)
    {
        var response = await client.PostAsJsonAsync(path, body);
        Assert.True(response.IsSuccessStatusCode, $"POST {path} returned {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return response.StatusCode == HttpStatusCode.NoContent
            ? default
            : await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}
