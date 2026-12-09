namespace WorkoutTracker.Api.Commands;

/// <summary>
/// <c>dotnet WorkoutTracker.Api.dll test-alert</c>, run on the server. Sends one
/// test report, to prove that error alerts reach the maintainer.
/// </summary>
public static class TestAlertCommand
{
    public const string Name = "test-alert";

    /// <summary>Returns the process exit code: 0 when a report was sent on its way.</summary>
    public static async Task<int> RunAsync(IServiceProvider services, TextWriter output)
    {
        // Registered only when Sentry:Dsn is set.
        if (services.GetService<IHub>() is not { IsEnabled: true } hub)
        {
            output.WriteLine("Error alerts are off: Sentry__Dsn is not set. Nothing was sent.");
            return 1;
        }

        var report = new SentryEvent
        {
            Level = SentryLevel.Error,
            Message = new SentryMessage { Message = "Test alert from Workout Tracker" },
        };
        // Its own group every time, so Sentry treats each test as new and emails again.
        report.SetFingerprint([Name, Guid.NewGuid().ToString()]);
        hub.CaptureEvent(report);
        await hub.FlushAsync(TimeSpan.FromSeconds(10));

        output.WriteLine("Test report sent. It should show up in Sentry, with an email, within a few minutes.");
        output.WriteLine("If it doesn't, check that Sentry__Dsn is the DSN of your project.");
        return 0;
    }
}
