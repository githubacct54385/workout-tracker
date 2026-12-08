using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using WorkoutTracker.Api.Data;
using WorkoutTracker.Shared.Time;

namespace WorkoutTracker.IntegrationTests;

/// <summary>
/// Starts the API against its own empty SQLite file, so the startup migration
/// runs on a clean database for every test class. The file is deleted afterwards.
/// </summary>
public class TestAppFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"workouttracker-test-{Guid.NewGuid():N}.db");

    /// <summary>
    /// The clock the app reads "now" from (its <see cref="TimeProvider"/>). It
    /// starts at the real current time and only moves when a test moves it:
    /// <c>Clock.Advance(TimeSpan.FromDays(1))</c> goes to the next day. It cannot
    /// go back in time. Tests in one class share it, so read
    /// <see cref="Today"/> after any move instead of assuming a date.
    /// </summary>
    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    /// <summary>The clock's current UTC date: a valid "today" for <see cref="LocalDateHeader"/>.</summary>
    public DateOnly Today => DateOnly.FromDateTime(Clock.GetUtcNow().UtcDateTime);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting($"ConnectionStrings:{DatabaseSetup.ConnectionStringName}", $"Data Source={_databasePath}");

        builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock)));

        // Every test request comes from the same place, so don't let the per-visitor limit get in the way.
        builder.UseSetting("RateLimits:SignInPerMinute", "10000");

        // Some tests make the database reject a write on purpose (for example the
        // one-session-per-day rule). EF Core logs those as errors before the test
        // catches the exception, which looks like a failure in the CI log. Failed
        // writes still surface as exceptions, so the tests lose nothing.
        builder.UseSetting("Logging:LogLevel:Microsoft.EntityFrameworkCore.Database.Command", "None");
        builder.UseSetting("Logging:LogLevel:Microsoft.EntityFrameworkCore.Update", "None");
    }

    /// <summary>Creates a DbContext in its own scope; dispose the scope when done.</summary>
    public (IServiceScope Scope, AppDbContext Db) CreateDbContext()
    {
        var scope = Services.CreateScope();
        return (scope, scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    /// <summary>
    /// A client on https://localhost that keeps cookies, like a browser. The
    /// sign-in cookie is Secure, so it is only sent over HTTPS.
    /// </summary>
    public HttpClient CreateBrowserClient() =>
        CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = true,
            AllowAutoRedirect = false,
        });

    /// <summary>
    /// Like <see cref="CreateBrowserClient"/>, and every request also sends the
    /// clock's date as the user's local date (<see cref="LocalDateHeader"/>),
    /// read when the request is sent, so it follows <see cref="Clock"/>.
    /// </summary>
    public HttpClient CreateBrowserClientWithLocalDate() =>
        CreateDefaultClient(new Uri("https://localhost"), new LocalDateHandler(this), new CookieContainerHandler());

    /// <summary>Creates a user directly in the database and returns its ID.</summary>
    public async Task<Guid> CreateUserAsync(string? email = null)
    {
        using var scope = Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser<Guid>>>();
        email ??= $"user-{Guid.NewGuid():N}@example.test";
        var user = new IdentityUser<Guid> { UserName = email, Email = email };
        var result = await users.CreateAsync(user);
        Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(e => e.Description)));
        return user.Id;
    }

    /// <summary>Adds the clock's date as the local-date header to each request.</summary>
    private sealed class LocalDateHandler(TestAppFactory factory) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (!request.Headers.Contains(LocalDateHeader.Name))
            {
                request.Headers.Add(LocalDateHeader.Name, LocalDateHeader.ToHeaderValue(factory.Today));
            }

            return base.SendAsync(request, cancellationToken);
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        foreach (var suffix in new[] { "", "-wal", "-shm" })
        {
            File.Delete(_databasePath + suffix);
        }
    }
}
