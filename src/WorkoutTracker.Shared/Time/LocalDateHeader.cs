using System.Globalization;

namespace WorkoutTracker.Shared.Time;

/// <summary>
/// The request header that carries the user's local date ("today" on their
/// device). The browser adds it to every API request; the API accepts it only
/// when it is within one day of the server's UTC date.
/// </summary>
public static class LocalDateHeader
{
    public const string Name = "X-Local-Date";

    /// <summary>The date format of the header value, for example 2026-12-03.</summary>
    public const string Format = "yyyy-MM-dd";

    /// <summary>Formats a date as a header value.</summary>
    public static string ToHeaderValue(DateOnly date) => date.ToString(Format, CultureInfo.InvariantCulture);

    /// <summary>Parses a header value; false when it is not a date in <see cref="Format"/>.</summary>
    public static bool TryParse(string? value, out DateOnly date) =>
        DateOnly.TryParseExact(value, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}
