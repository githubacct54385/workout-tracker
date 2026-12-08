using System.Net;
using System.Net.Http.Json;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Web.Plans;

/// <summary>Outcome of creating or regenerating a plan, with messages to show.</summary>
public sealed record PlanSaveResult(PlanDto? Plan, IReadOnlyList<string> Errors);

/// <summary>Calls the plan API for the signed-in user.</summary>
public sealed class PlanClient(HttpClient http)
{
    /// <summary>The plan that applies today, or null when there is none.</summary>
    public Task<PlanDto?> GetCurrentAsync() => GetAsync("api/plans/current");

    /// <summary>A regenerated plan that starts after today, or null.</summary>
    public Task<PlanDto?> GetNextAsync() => GetAsync("api/plans/next");

    public Task<PlanSaveResult> CreateAsync(PlanChoicesRequest choices) => PostAsync("api/plans", choices);

    public Task<PlanSaveResult> RegenerateAsync(PlanChoicesRequest choices) => PostAsync("api/plans/regenerate", choices);

    /// <summary>What can be added to a plan day.</summary>
    public async Task<IReadOnlyList<AddableExerciseDto>> GetAddableAsync(Guid planDayId) =>
        await http.GetFromJsonAsync<IReadOnlyList<AddableExerciseDto>>(
            $"api/plans/days/{planDayId}/exercise-options", ApiJson.Options) ?? [];

    public Task<PlanSaveResult> AddExerciseAsync(Guid planDayId, Guid exerciseId) =>
        SaveAsync(() => http.PostAsJsonAsync(
            $"api/plans/days/{planDayId}/exercises", new AddExerciseRequest(exerciseId), ApiJson.Options));

    public Task<PlanSaveResult> RemoveExerciseAsync(Guid plannedExerciseId) =>
        SaveAsync(() => http.DeleteAsync($"api/plans/exercises/{plannedExerciseId}"));

    private async Task<PlanDto?> GetAsync(string url)
    {
        using var response = await http.GetAsync(url);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<PlanDto>(ApiJson.Options);
    }

    private Task<PlanSaveResult> PostAsync(string url, PlanChoicesRequest choices) =>
        SaveAsync(() => http.PostAsJsonAsync(url, choices, ApiJson.Options));

    private static async Task<PlanSaveResult> SaveAsync(Func<Task<HttpResponseMessage>> send)
    {
        try
        {
            using var response = await send();
            if (response.IsSuccessStatusCode)
            {
                return new PlanSaveResult(await response.Content.ReadFromJsonAsync<PlanDto>(ApiJson.Options), []);
            }

            var problem = await ReadProblemAsync(response);
            var errors = problem?.Errors?.SelectMany(e => e.Value).ToArray();
            return new PlanSaveResult(
                null,
                errors is { Length: > 0 } ? errors : [problem?.Detail ?? problem?.Title ?? "Couldn't save your plan. Please try again."]);
        }
        catch (HttpRequestException)
        {
            return new PlanSaveResult(null, ["Couldn't reach the server. Check your connection and try again."]);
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

    private sealed record ProblemResponse(string? Title, string? Detail, Dictionary<string, string[]>? Errors);
}
