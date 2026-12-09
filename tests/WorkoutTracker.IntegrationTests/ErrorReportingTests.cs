using System.Collections.Concurrent;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sentry.AspNetCore;
using Sentry.Extensibility;
using Sentry.Protocol.Envelopes;
using WorkoutTracker.Api.Commands;

namespace WorkoutTracker.IntegrationTests;

/// <summary>
/// What an error report contains. A stand-in keeps the reports in memory, so
/// nothing is sent anywhere.
/// </summary>
public sealed class ErrorReportingTests : IClassFixture<ErrorReportingTests.ReportingFactory>
{
    private const string Email = "someone@example.test";
    private const string Secret = "hunter2-secret-value";

    private readonly ReportingFactory _factory;

    public ErrorReportingTests(ReportingFactory factory) => _factory = factory;

    [Fact]
    public async Task AnUnhandledErrorIsReportedWithoutPersonalData()
    {
        var client = _factory.CreateBrowserClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/test/throw?token={Secret}")
        {
            Content = new StringContent($"{{\"password\":\"{Secret}\"}}", Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("Cookie", $"session={Secret}");
        request.Headers.Add("Authorization", $"Bearer {Secret}");

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.SendAsync(request));

        var report = await _factory.ReportContaining("/test/throw");
        Assert.Contains("InvalidOperationException", report, StringComparison.Ordinal);
        Assert.DoesNotContain(Email, report, StringComparison.Ordinal);
        Assert.DoesNotContain(Secret, report, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ALoggedErrorIsReportedWithoutItsValues()
    {
        var client = _factory.CreateBrowserClient();

        using var response = await client.GetAsync("/test/log");

        var report = await _factory.ReportContaining("Could not reach {Address}");
        Assert.DoesNotContain(Email, report, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheTestAlertCommandSendsAReport()
    {
        var output = new StringWriter();

        var exitCode = await TestAlertCommand.RunAsync(_factory.Services, output);

        Assert.Equal(0, exitCode);
        await _factory.ReportContaining("Test alert from Workout Tracker");
    }

    [Fact]
    public async Task TheTestAlertCommandSaysWhenAlertsAreOff()
    {
        using var factory = new TestAppFactory();
        var output = new StringWriter();

        var exitCode = await TestAlertCommand.RunAsync(factory.Services, output);

        Assert.Equal(1, exitCode);
        Assert.Contains("Nothing was sent", output.ToString(), StringComparison.Ordinal);
    }

    public sealed class ReportingFactory : TestAppFactory
    {
        private readonly KeptReports _reports = new();

        public async Task<string> ReportContaining(string text)
        {
            for (var attempt = 0; attempt < 100; attempt++)
            {
                if (_reports.Sent.FirstOrDefault(r => r.Contains(text, StringComparison.Ordinal)) is { } report)
                {
                    return report;
                }

                await Task.Delay(50);
            }

            Assert.Fail($"No report containing '{text}'. Got: {string.Join("\n", _reports.Sent)}");
            return "";
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("Sentry:Dsn", "https://key@sentry.example.test/1");
            builder.ConfigureTestServices(services =>
            {
                services.Configure<SentryAspNetCoreOptions>(options => options.Transport = _reports);
                services.AddSingleton<IStartupFilter, FailingRoutes>();
            });
        }
    }

    private sealed class KeptReports : ITransport
    {
        public ConcurrentQueue<string> Sent { get; } = new();

        public async Task SendEnvelopeAsync(Envelope envelope, CancellationToken cancellationToken = default)
        {
            using var stream = new MemoryStream();
            await envelope.SerializeAsync(stream, null, cancellationToken);
            Sent.Enqueue(Encoding.UTF8.GetString(stream.ToArray()));
        }
    }

    /// <summary>Two routes that only exist here: one throws, one logs an error.</summary>
    private sealed class FailingRoutes : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (context, following) =>
            {
                if (context.Request.Path == "/test/throw")
                {
                    throw new InvalidOperationException($"No plan for {Email}");
                }

                if (context.Request.Path == "/test/log")
                {
                    var logger = context.RequestServices.GetRequiredService<ILogger<ErrorReportingTests>>();
#pragma warning disable CA1848, CA2254 // A one-off log call in a test.
                    logger.LogError(new InvalidOperationException(Email), "Could not reach {Address}", Email);
#pragma warning restore CA1848, CA2254
                    return;
                }

                await following(context);
            });
            next(app);
        };
    }
}
