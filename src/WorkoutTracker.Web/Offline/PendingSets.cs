using System.Net.Http.Json;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Sync;

namespace WorkoutTracker.Web.Offline;

/// <summary>
/// The sets saved on this device and not yet on the server, kept per user, so
/// one user's sets are never sent under another's sign-in.
/// </summary>
public sealed class PendingSets(HttpClient http, DeviceStore store)
{
    private Task<int>? _syncing;

    /// <summary>Why the server refused a set at the last sync; null when it didn't.</summary>
    public string? Problem { get; private set; }

    public async Task<IReadOnlyList<SyncSetDto>> GetAsync() =>
        await KeyAsync() is { } key ? await store.GetAsync<List<SyncSetDto>>(key) ?? [] : [];

    /// <summary>Saves a set on the device; false when the browser won't store it.</summary>
    public async Task<bool> AddAsync(SyncSetDto save) =>
        await KeyAsync() is { } key && await store.SetAsync(key, OfflineSets.Enqueue(await GetAsync(), save));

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
        var sent = (await GetAsync()).Take(SyncSetsRequest.MaxSets).ToList();
        if (sent.Count == 0)
        {
            return 0;
        }

        try
        {
            using var response = await http.PostAsJsonAsync("api/sync/sets", new SyncSetsRequest(sent), ApiJson.Options);
            if (response.IsSuccessStatusCode
                && await response.Content.ReadFromJsonAsync<SyncSetsResponse>(ApiJson.Options) is { } answer)
            {
                Problem = answer.Results.FirstOrDefault(r => r.Status == SyncStatus.Rejected)?.Error;

                // A set changed while this was on its way stays for the next try.
                var done = answer.Results.Select(r => r.Id).ToHashSet();
                var left = (await GetAsync()).Where(s => !done.Contains(s.Id) || !sent.Contains(s)).ToList();
                if (await KeyAsync() is { } key)
                {
                    await store.SetAsync(key, left);
                }

                return left.Count;
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            // Still offline.
        }

        return (await GetAsync()).Count;
    }

    private async Task<string?> KeyAsync() =>
        await store.GetAsync<CurrentUserResponse>(DeviceKeys.User) is { } user ? DeviceKeys.Queue(user.Id) : null;
}
