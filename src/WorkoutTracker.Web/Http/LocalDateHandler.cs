using WorkoutTracker.Shared.Time;

namespace WorkoutTracker.Web.Http;

/// <summary>
/// Adds the browser's local date to every API request, so the API knows the
/// user's "today" (see <see cref="LocalDateHeader"/>). Blazor WebAssembly uses
/// the browser's time zone for local time.
/// </summary>
public sealed class LocalDateHandler(TimeProvider timeProvider) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        request.Headers.Remove(LocalDateHeader.Name);
        request.Headers.Add(LocalDateHeader.Name, LocalDateHeader.ToHeaderValue(today));
        return base.SendAsync(request, cancellationToken);
    }
}
