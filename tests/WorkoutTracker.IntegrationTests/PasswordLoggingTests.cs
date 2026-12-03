using System.Collections.Concurrent;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.IntegrationTests;

/// <summary>Records every log message the app writes, at every level.</summary>
public sealed class CapturingLoggerProvider : ILoggerProvider
{
    public ConcurrentQueue<string> Messages { get; } = new();

    public ILogger CreateLogger(string categoryName) => new CapturingLogger(categoryName, Messages);

    public void Dispose()
    {
    }

    private sealed class CapturingLogger(string category, ConcurrentQueue<string> messages) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            messages.Enqueue($"{logLevel} {category}: {formatter(state, exception)} {exception}");
    }
}

public sealed class LogCapturingAppFactory : TestAppFactory
{
    public CapturingLoggerProvider Logs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureLogging(logging => logging
            .AddProvider(Logs)
            .AddFilter<CapturingLoggerProvider>(category: null, LogLevel.Trace));
    }
}

public class PasswordLoggingTests(LogCapturingAppFactory factory) : IClassFixture<LogCapturingAppFactory>
{
    [Fact]
    public async Task Passwords_AreNeverWrittenToTheLogs()
    {
        var password = $"secret-{Guid.NewGuid():N}";
        var email = $"user-{Guid.NewGuid():N}@example.test";
        var client = factory.CreateBrowserClient();

        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { Email = email, Password = password });
        await client.PostAsync("/api/auth/logout", null);
        await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = password });
        await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = password + "-wrong" });

        Assert.NotEmpty(factory.Logs.Messages);
        Assert.DoesNotContain(factory.Logs.Messages, message => message.Contains(password, StringComparison.Ordinal));
    }
}
