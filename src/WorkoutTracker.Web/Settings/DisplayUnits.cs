using System.Net.Http.Json;
using Microsoft.AspNetCore.Components.Authorization;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;
using WorkoutTracker.Web.Offline;

namespace WorkoutTracker.Web.Settings;

/// <summary>
/// The signed-in user's display units, loaded once from GET /api/settings and
/// shared by every page. Pages show weights and distances through this, so a
/// change on the settings page shows everywhere at once.
/// </summary>
public sealed class DisplayUnits : IDisposable
{
    /// <summary>Units shown when nobody is signed in or the API can't be reached.</summary>
    public static readonly UserSettingsDto Default = new(WeightUnit.Lb, DistanceUnit.Miles);

    private readonly HttpClient _http;
    private readonly DeviceStore _store;
    private readonly AuthenticationStateProvider _auth;
    private Task<UserSettingsDto>? _loading;

    public DisplayUnits(HttpClient http, AuthenticationStateProvider auth, DeviceStore store)
    {
        _store = store;
        _http = http;
        _auth = auth;

        // Another user may sign in on the same device, so forget the cached units.
        _auth.AuthenticationStateChanged += OnAuthenticationStateChanged;
    }

    /// <summary>Raised after the units change, so open pages can redraw.</summary>
    public event Action? Changed;

    /// <summary>The current units, loading them from the API the first time.</summary>
    public Task<UserSettingsDto> GetAsync() => _loading ??= LoadAsync();

    /// <summary>Saves new units and tells open pages about them.</summary>
    public async Task<bool> SaveAsync(UserSettingsDto units)
    {
        using var response = await _http.PutAsJsonAsync("api/settings", units);
        if (!response.IsSuccessStatusCode)
        {
            return false;
        }

        var saved = await response.Content.ReadFromJsonAsync<UserSettingsDto>() ?? units;
        _loading = Task.FromResult(saved);
        Changed?.Invoke();
        return true;
    }

    public void Dispose() => _auth.AuthenticationStateChanged -= OnAuthenticationStateChanged;

    private async Task<UserSettingsDto> LoadAsync()
    {
        try
        {
            using var response = await _http.GetAsync("api/settings");
            if (response.IsSuccessStatusCode)
            {
                var units = await response.Content.ReadFromJsonAsync<UserSettingsDto>() ?? Default;
                await _store.SetAsync(DeviceKeys.Units, units);
                return units;
            }
        }
        catch (HttpRequestException)
        {
            // Offline: fall through to what was last loaded.
        }

        // Not cached, so the next call tries again.
        _loading = null;
        return await _store.GetAsync<UserSettingsDto>(DeviceKeys.Units) ?? Default;
    }

    private void OnAuthenticationStateChanged(Task<AuthenticationState> state)
    {
        _loading = null;
        Changed?.Invoke();
    }
}
