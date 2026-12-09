using Sentry.AspNetCore;

namespace WorkoutTracker.Api.Monitoring;

/// <summary>
/// Sends server errors to Sentry, which emails the maintainer. Off unless the
/// Sentry:Dsn setting is set. A report says what failed and where in the code,
/// without personal data: error messages and logged values are removed,
/// because either can quote an email address or something a user typed.
/// </summary>
public static class ErrorReporting
{
    public const string DsnSetting = "Sentry:Dsn";

    private const string Removed = "(removed)";

    public static void AddErrorReporting(this WebApplicationBuilder builder)
    {
        if (string.IsNullOrWhiteSpace(builder.Configuration[DsnSetting]))
        {
            return;
        }

        builder.WebHost.UseSentry((Action<SentryAspNetCoreOptions>)Configure);
    }

    private static void Configure(SentryAspNetCoreOptions options)
    {
        options.SendDefaultPii = false;
        options.MaxRequestBodySize = Sentry.Extensibility.RequestSize.None;
        // Errors only: no performance traces, no usage sessions.
        options.TracesSampleRate = 0;
        options.AutoSessionTracking = false;
        // Breadcrumbs are earlier log lines, which can name people.
        options.MaxBreadcrumbs = 0;
        options.SetBeforeSend(RemovePersonalData);
    }

    private static SentryEvent RemovePersonalData(SentryEvent report)
    {
        // Keep the method and address; drop the query string, cookies, headers and body.
        var request = report.Request;
        report.Request = new SentryRequest
        {
            Method = request.Method,
            Url = request.Url?.Split('?', '#')[0],
        };
        report.User = new SentryUser();
        report.ServerName = null;

        // A logged error keeps its wording, with the placeholders left unfilled.
        if (report.Message is { } message)
        {
            report.Message = new SentryMessage { Message = message.Message ?? Removed };
        }

        // Tags and extras hold the values a log line was filled in with.
        foreach (var key in report.Tags.Keys.ToArray())
        {
            report.UnsetTag(key);
        }

        foreach (var key in report.Extra.Keys.ToArray())
        {
            report.SetExtra(key, Removed);
        }

        foreach (var exception in report.SentryExceptions ?? [])
        {
            exception.Value = Removed;
        }

        return report;
    }
}
