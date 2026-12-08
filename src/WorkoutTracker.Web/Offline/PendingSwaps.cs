using System.Net;
using System.Net.Http.Json;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Sync;

namespace WorkoutTracker.Web.Offline;

/// <summary>
/// The swaps for today saved on this device and not yet on the server, kept per
/// user. They are sent in the order made; a swap from an earlier day is dropped,
/// since its sets already say which exercise was done.
/// </summary>
public sealed class PendingSwaps(HttpClient http, DeviceStore store)
{
    private Task<int>? _syncing;

    public async Task<IReadOnlyList<PendingSwap>> GetAsync() =>
        await KeyAsync() is { } key ? await store.GetAsync<List<PendingSwap>>(key) ?? [] : [];

    /// <summary>Saves a swap on the device; false when the browser won't store it.</summary>
    public async Task<bool> AddAsync(PendingSwap swap) =>
        await KeyAsync() is { } key && await store.SetAsync(key, (List<PendingSwap>)[.. await GetAsync(), swap]);

    /// <summary>Sends what's waiting. Returns how many are still waiting.</summary>
    public async Task<int> SyncAsync()
    {
        _syncing ??= SendAsync();
        try
        {
            return await _syncing;
        }
        finally
        {
            _syncing = null;
        }
    }

    private async Task<int> SendAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        while ((await GetAsync()) is [var next, ..])
        {
            if (next.Date == today)
            {
                try
                {
                    using var response = await http.PutAsJsonAsync(
                        $"api/today/exercises/{next.PlannedExerciseId}/swap", new SwapExerciseRequest(next.ExerciseId), ApiJson.Options);

                    // A refusal (the plan changed meanwhile) will never succeed; anything else is tried again.
                    if (!response.IsSuccessStatusCode && response.StatusCode is not (HttpStatusCode.NotFound or HttpStatusCode.BadRequest))
                    {
                        break;
                    }
                }
                catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
                {
                    break;
                }
            }

            if (await KeyAsync() is not { } key || !await store.SetAsync(key, (List<PendingSwap>)[.. (await GetAsync()).Skip(1)]))
            {
                break;
            }
        }

        return (await GetAsync()).Count;
    }

    private async Task<string?> KeyAsync() =>
        await store.GetAsync<CurrentUserResponse>(DeviceKeys.User) is { } user ? DeviceKeys.Swaps(user.Id) : null;
}
