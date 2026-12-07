using System.Text.Json;
using Microsoft.JSInterop;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Web.Offline;

/// <summary>Keeps small pieces of data in the browser's local storage, so they survive without a connection.</summary>
public sealed class DeviceStore(IJSRuntime js)
{
    private const string Prefix = "wt.";

    public async Task<T?> GetAsync<T>(string key)
    {
        try
        {
            var json = await js.InvokeAsync<string?>("localStorage.getItem", Prefix + key);
            return json is null ? default : JsonSerializer.Deserialize<T>(json, ApiJson.Options);
        }
        catch (Exception exception) when (exception is JSException or JsonException)
        {
            // Storage is turned off, or an older version saved something else.
            return default;
        }
    }

    public async Task<bool> SetAsync<T>(string key, T value)
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", Prefix + key, JsonSerializer.Serialize(value, ApiJson.Options));
            return true;
        }
        catch (JSException)
        {
            return false;
        }
    }

    public async Task RemoveAsync(string key)
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.removeItem", Prefix + key);
        }
        catch (JSException)
        {
            // Nothing was stored.
        }
    }
}
