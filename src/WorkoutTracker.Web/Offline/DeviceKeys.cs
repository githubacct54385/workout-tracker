namespace WorkoutTracker.Web.Offline;

/// <summary>The names of what is kept on the device.</summary>
public static class DeviceKeys
{
    /// <summary>Who is signed in, so the app can open without a connection.</summary>
    public const string User = "user";

    /// <summary>Today's workout as last loaded.</summary>
    public const string Today = "today";

    /// <summary>The units as last loaded.</summary>
    public const string Units = "units";

    public static string Queue(Guid userId) => $"queue.{userId}";

    public static string Swaps(Guid userId) => $"swaps.{userId}";
}
