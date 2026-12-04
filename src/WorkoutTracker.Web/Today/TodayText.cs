using System.Globalization;

namespace WorkoutTracker.Web.Today;

/// <summary>Small text helpers shared by the Today components.</summary>
public static class TodayText
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

    /// <summary>"1 exercise", "5 exercises".</summary>
    public static string Plural(int count, string noun) =>
        string.Create(English, $"{count} {noun}{(count == 1 ? "" : "s")}");

    /// <summary>"Thursday, Dec 3".</summary>
    public static string ShortDate(DateOnly date) => date.ToString("dddd, MMM d", English);

    /// <summary>"Thursday, December 3".</summary>
    public static string LongDate(DateOnly date) => date.ToString("dddd, MMMM d", English);

    /// <summary>"Friday".</summary>
    public static string DayName(DateOnly date) => date.ToString("dddd", English);
}
