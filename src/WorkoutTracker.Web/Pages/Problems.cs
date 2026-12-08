using System.Net.Http.Json;
using System.Text.Json;

namespace WorkoutTracker.Web.Pages;

/// <summary>Reads why the API refused a request.</summary>
internal static class Problems
{
    public static async Task<string> ReadAsync(HttpResponseMessage response)
    {
        const string fallback = "That didn't work. Please try again.";
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<Problem>();
            return problem?.Errors?.SelectMany(e => e.Value).FirstOrDefault() ?? problem?.Title ?? fallback;
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            return fallback;
        }
    }

    private sealed record Problem(string? Title, Dictionary<string, string[]>? Errors);
}
