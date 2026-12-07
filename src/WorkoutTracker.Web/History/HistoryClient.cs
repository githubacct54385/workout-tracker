using System.Net.Http.Json;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Web.History;

/// <summary>Calls the history API for the signed-in user.</summary>
public sealed class HistoryClient(HttpClient http)
{
    public async Task<int> GetStreakAsync() =>
        (await http.GetFromJsonAsync<StreakDto>("api/history/streak", ApiJson.Options))?.Days ?? 0;

    public async Task<HistoryPageDto> GetPageAsync(int page) =>
        (await http.GetFromJsonAsync<HistoryPageDto>($"api/history?page={page}", ApiJson.Options))!;

    public async Task<IReadOnlyList<ExerciseProgressDto>> GetExercisesAsync() =>
        (await http.GetFromJsonAsync<List<ExerciseProgressDto>>("api/history/exercises", ApiJson.Options))!;
}
