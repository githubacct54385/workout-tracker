using System.Diagnostics.CodeAnalysis;
using WorkoutTracker.Shared.Time;

namespace WorkoutTracker.Api.Services;

/// <summary>
/// The signed-in user's "today". The browser sends its local date in the
/// <see cref="LocalDateHeader.Name"/> header; it is accepted only when it is
/// within one day of the server's UTC date, which covers every time zone.
/// Controllers that need "today" add <see cref="Filters.RequireLocalDateAttribute"/>
/// so a missing or wrong header is a 400 before the action runs.
/// </summary>
public interface IUserClock
{
    /// <summary>The user's local date. Throws when the header is missing or not accepted.</summary>
    DateOnly Today { get; }

    /// <summary>Reads and checks the header; <paramref name="error"/> says why when it fails.</summary>
    bool TryGetToday(out DateOnly today, [NotNullWhen(false)] out string? error);
}

public sealed class UserClock(IHttpContextAccessor httpContextAccessor, TimeProvider timeProvider) : IUserClock
{
    /// <summary>How far the user's date may be from the server's UTC date, in days.</summary>
    public const int MaxDaysFromUtc = 1;

    public DateOnly Today =>
        TryGetToday(out var today, out var error) ? today : throw new InvalidOperationException(error);

    public bool TryGetToday(out DateOnly today, [NotNullWhen(false)] out string? error)
    {
        today = default;
        var values = httpContextAccessor.HttpContext?.Request.Headers[LocalDateHeader.Name] ?? default;
        if (values.Count == 0 || string.IsNullOrWhiteSpace(values[0]))
        {
            error = $"The {LocalDateHeader.Name} header is missing. Send your local date as {LocalDateHeader.Format}.";
            return false;
        }

        if (values.Count > 1 || !LocalDateHeader.TryParse(values[0], out var date))
        {
            error = $"The {LocalDateHeader.Name} header must be one date in the format {LocalDateHeader.Format}.";
            return false;
        }

        var utcToday = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        if (Math.Abs(date.DayNumber - utcToday.DayNumber) > MaxDaysFromUtc)
        {
            error = $"The {LocalDateHeader.Name} header is more than {MaxDaysFromUtc} day from the server's date. Check the date on your device.";
            return false;
        }

        today = date;
        error = null;
        return true;
    }
}
