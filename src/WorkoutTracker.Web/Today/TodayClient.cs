using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Web.Today;

/// <summary>Calls GET /api/today and the set API for the signed-in user.</summary>
public sealed class TodayClient(HttpClient http)
{
    private const string Offline = "Couldn't reach the server. Check your connection and try again.";

    /// <summary>Today's workout (or rest day); null when the user has no plan.</summary>
    public async Task<TodayDto?> GetAsync()
    {
        using var response = await http.GetAsync("api/today");
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TodayDto>(ApiJson.Options);
    }

    /// <summary>A coming-up training day, read-only; null on a rest day.</summary>
    public async Task<DayPreviewDto?> GetPreviewAsync(DateOnly date)
    {
        using var response = await http.GetAsync(string.Create(CultureInfo.InvariantCulture, $"api/today/preview/{date:yyyy-MM-dd}"));
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<DayPreviewDto>(ApiJson.Options);
    }

    /// <summary>An earlier day, read-only: the sets logged that day and its stats.</summary>
    public async Task<PastDayDto?> GetPastAsync(DateOnly date) =>
        await http.GetFromJsonAsync<PastDayDto>(
            string.Create(CultureInfo.InvariantCulture, $"api/today/past/{date:yyyy-MM-dd}"), ApiJson.Options);

    /// <summary>
    /// Logs a set. Sending the same request again (same set ID) is safe: the
    /// set is only logged once. Returns null when it worked, or a message to show.
    /// </summary>
    public Task<string?> LogSetAsync(LogSetRequest request) =>
        SendAsync(() => http.PostAsJsonAsync("api/sets", request, ApiJson.Options), "Couldn't log the set.");

    /// <summary>Changes a set's reps and weight. Returns null when it worked, or a message to show.</summary>
    public Task<string?> EditSetAsync(Guid setId, EditSetRequest request) =>
        SendAsync(() => http.PutAsJsonAsync($"api/sets/{setId}", request, ApiJson.Options), "Couldn't save the set.");

    /// <summary>Deletes a set. Returns null when it worked, or a message to show.</summary>
    public Task<string?> DeleteSetAsync(Guid setId) =>
        SendAsync(() => http.DeleteAsync($"api/sets/{setId}"), "Couldn't delete the set.");

    private static async Task<string?> SendAsync(Func<Task<HttpResponseMessage>> send, string fallback)
    {
        try
        {
            using var response = await send();
            if (response.IsSuccessStatusCode)
            {
                return null;
            }

            var problem = await ReadProblemAsync(response);
            return problem?.Title ?? problem?.Detail ?? $"{fallback} Please try again.";
        }
        catch (HttpRequestException)
        {
            return Offline;
        }
    }

    private static async Task<ProblemResponse?> ReadProblemAsync(HttpResponseMessage response)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ProblemResponse>();
        }
        catch (Exception exception) when (exception is System.Text.Json.JsonException or NotSupportedException)
        {
            return null;
        }
    }

    private sealed record ProblemResponse(string? Title, string? Detail);
}
