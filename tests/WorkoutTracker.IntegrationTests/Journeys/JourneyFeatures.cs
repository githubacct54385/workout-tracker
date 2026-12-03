namespace WorkoutTracker.IntegrationTests.Journeys;

/// <summary>
/// The switches that turn on the journey steps in #31. Each one is the skip
/// reason for the steps that need a feature that is not built yet.
/// </summary>
/// <remarks>
/// <para>
/// To turn on a feature's steps, set its constant to <c>null</c>. That one change
/// un-skips its tests in <see cref="FirstTwoWeeksJourneyTests"/> and makes
/// <see cref="FirstTwoWeeksJourney"/> run those steps when it replays the
/// journey for later steps.
/// </para>
/// <para>
/// The features build on each other in this order: #18, #19, #20, #27. A step
/// is marked with the last feature it needs, so a switch is only turned on
/// once every switch above it is on.
/// </para>
/// </remarks>
internal static class JourneyFeatures
{
    /// <summary>#18: create and regenerate a plan, the fake clock and <c>X-Local-Date</c>.</summary>
    public const string? Plans = "Needs #18 (create and regenerate a plan)";

    /// <summary>#19: <c>GET /api/today</c> shows today's workout.</summary>
    public const string? Today = "Needs #19 (show today's workout)";

    /// <summary>#20: log sets with one click.</summary>
    public const string? SetLogging = "Needs #20 (log sets with one click)";

    /// <summary>#27: weight suggestions.</summary>
    public const string? WeightSuggestions = "Needs #27 (weight suggestions)";

    /// <summary>True when the feature with this skip reason is built.</summary>
    public static bool IsOn(string? needs) => needs is null;
}
