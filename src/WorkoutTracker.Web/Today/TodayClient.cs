using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Sync;
using WorkoutTracker.Web.Offline;

namespace WorkoutTracker.Web.Today;

/// <summary>
/// Calls GET /api/today and the set API for the signed-in user. Without a
/// connection, today's workout comes from the copy on the device and set
/// changes wait in <see cref="PendingSets"/>.
/// </summary>
public sealed class TodayClient(HttpClient http, DeviceStore store, PendingSets queue, PendingSwaps swaps)
{
    private const string Offline = "Couldn't reach the server. Check your connection and try again.";

    // How long a set change waits for the server before it's saved on the device.
    private static readonly TimeSpan SaveTimeout = TimeSpan.FromSeconds(8);

    /// <summary>True when the last load of today came from the device.</summary>
    public bool IsOffline { get; private set; }

    /// <summary>Today's workout (or rest day); null when the user has no plan.</summary>
    public async Task<TodayDto?> GetAsync()
    {
        await swaps.SyncAsync();
        await queue.SyncAsync();
        try
        {
            using var response = await http.GetAsync("api/today");
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                IsOffline = false;
                await store.RemoveAsync(DeviceKeys.Today);
                return null;
            }

            response.EnsureSuccessStatusCode();
            var today = await response.Content.ReadFromJsonAsync<TodayDto>(ApiJson.Options);
            IsOffline = false;
            if (today is not null)
            {
                await store.SetAsync(DeviceKeys.Today, today);
                today = await WithPendingAsync(today);
            }

            return today;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            if (await store.GetAsync<TodayDto>(DeviceKeys.Today) is { } saved && saved.Date == DateOnly.FromDateTime(DateTime.Now))
            {
                IsOffline = true;
                return await WithPendingAsync(saved);
            }

            throw new HttpRequestException("Today's workout isn't saved on this device.", exception);
        }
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
    /// Swaps an exercise for today, or from now on. Without a connection, a swap for today is
    /// saved on the device; changing the plan needs one. Returns null when it worked, or a message to show.
    /// </summary>
    public async Task<string?> SwapAsync(Guid plannedExerciseId, Guid exerciseId, bool fromNowOn)
    {
        var save = new PendingSwap(DateOnly.FromDateTime(DateTime.Now), plannedExerciseId, exerciseId);
        const string PlanNeedsConnection = "Changing your plan needs a connection. Swap it for today only for now.";

        // Earlier swaps still waiting go first, so a new one joins the line behind them.
        if (await swaps.SyncAsync() > 0)
        {
            return fromNowOn ? PlanNeedsConnection : await swaps.AddAsync(save) ? null : Offline;
        }

        try
        {
            using var timeout = new CancellationTokenSource(SaveTimeout);
            using var response = await http.PutAsJsonAsync(
                $"api/today/exercises/{plannedExerciseId}/swap", new SwapExerciseRequest(exerciseId, fromNowOn), ApiJson.Options, timeout.Token);
            if (response.IsSuccessStatusCode)
            {
                return null;
            }

            var conflict = response.StatusCode == HttpStatusCode.Conflict ? await ReadProblemAsync(response) : null;
            return conflict?.Title ?? "Couldn't swap the exercise. Reload and try again.";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return fromNowOn ? PlanNeedsConnection : await swaps.AddAsync(save) ? null : Offline;
        }
    }

    private async Task<TodayDto> WithPendingAsync(TodayDto today) =>
        OfflineSets.Apply(OfflineSwaps.Apply(today, await swaps.GetAsync()), await queue.GetAsync());

    /// <summary>
    /// Logs a set. Sending the same request again (same set ID) is safe: the
    /// set is only logged once. Returns null when it worked (on the server or
    /// saved on the device), or a message to show.
    /// </summary>
    public Task<string?> LogSetAsync(LogSetRequest request)
    {
        var now = DateTimeOffset.UtcNow;
        var save = new SyncSetDto(
            request.Id, DateOnly.FromDateTime(DateTime.Now), request.PlannedExerciseId, request.Reps, request.WeightLb, now, now, null, request.ExerciseId);
        return SendAsync(
            token => http.PostAsJsonAsync("api/sets", request, ApiJson.Options, token), save, "Couldn't log the set.");
    }

    /// <summary>Changes a set's reps and weight. Returns null when it worked, or a message to show.</summary>
    public Task<string?> EditSetAsync(Guid setId, EditSetRequest request) =>
        SendAsync(
            token => http.PutAsJsonAsync($"api/sets/{setId}", request, ApiJson.Options, token),
            Change(setId, request.Reps, request.WeightLb, deleted: false),
            "Couldn't save the set.");

    /// <summary>Deletes a set. Returns null when it worked, or a message to show.</summary>
    public Task<string?> DeleteSetAsync(Guid setId) =>
        SendAsync(
            token => http.DeleteAsync($"api/sets/{setId}", token),
            Change(setId, 0, null, deleted: true),
            "Couldn't delete the set.");

    private static SyncSetDto Change(Guid setId, int reps, decimal? weightLb, bool deleted)
    {
        var now = DateTimeOffset.UtcNow;
        return new SyncSetDto(
            setId, DateOnly.FromDateTime(DateTime.Now), Guid.Empty, reps, weightLb, now, now, deleted ? now : null);
    }

    private async Task<string?> SendAsync(
        Func<CancellationToken, Task<HttpResponseMessage>> send, SyncSetDto save, string fallback)
    {
        // A set still waiting isn't on the server yet, so its change joins it in the queue.
        if ((await queue.GetAsync()).Any(s => s.Id == save.Id))
        {
            await queue.AddAsync(save);
            await queue.SyncAsync();
            return null;
        }

        try
        {
            using var timeout = new CancellationTokenSource(SaveTimeout);
            using var response = await send(timeout.Token);
            if (response.IsSuccessStatusCode)
            {
                return null;
            }

            var problem = await ReadProblemAsync(response);
            return problem?.Title ?? problem?.Detail ?? $"{fallback} Please try again.";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return await queue.AddAsync(save) ? null : Offline;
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
