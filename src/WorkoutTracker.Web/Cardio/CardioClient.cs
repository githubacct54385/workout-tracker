using System.Globalization;
using System.Net.Http.Json;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Web.Cardio;

/// <summary>Calls the cardio API for the signed-in user.</summary>
public sealed class CardioClient(HttpClient http)
{
    public async Task<List<CardioEntryDto>> GetOnAsync(DateOnly date)
    {
        var day = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return (await http.GetFromJsonAsync<List<CardioEntryDto>>($"api/cardio?from={day}&to={day}", ApiJson.Options))!;
    }

    /// <summary>Logs a new entry, or changes one. Returns null when it worked, or a message to show.</summary>
    public Task<string?> SaveAsync(CardioRequest request, bool isNew) =>
        SendAsync(() => isNew
            ? http.PostAsJsonAsync("api/cardio", request, ApiJson.Options)
            : http.PutAsJsonAsync($"api/cardio/{request.Id}", request, ApiJson.Options));

    public Task<string?> DeleteAsync(Guid id) => SendAsync(() => http.DeleteAsync($"api/cardio/{id}"));

    private static async Task<string?> SendAsync(Func<Task<HttpResponseMessage>> send)
    {
        try
        {
            using var response = await send();
            return response.IsSuccessStatusCode ? null : "Couldn't save your cardio. Check the values and try again.";
        }
        catch (HttpRequestException)
        {
            return "Couldn't reach the server. Check your connection and try again.";
        }
    }
}
