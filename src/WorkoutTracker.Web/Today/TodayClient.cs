using System.Net;
using System.Net.Http.Json;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Web.Today;

/// <summary>Calls GET /api/today for the signed-in user.</summary>
public sealed class TodayClient(HttpClient http)
{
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
}
