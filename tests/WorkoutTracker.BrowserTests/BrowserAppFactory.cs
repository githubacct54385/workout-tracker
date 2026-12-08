using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using WorkoutTracker.Api.Data;

namespace WorkoutTracker.BrowserTests;

/// <summary>
/// Starts the real app with Kestrel on a free localhost port, so a browser can
/// open it, against its own empty SQLite file (deleted afterwards).
/// </summary>
/// <remarks>
/// The app serves plain HTTP. The sign-in cookie is Secure, and Chromium
/// treats http://localhost as a secure origin, so the cookie still works.
/// </remarks>
public sealed class BrowserAppFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"workouttracker-browser-{Guid.NewGuid():N}.db");

    public BrowserAppFactory()
    {
        // Port 0: Kestrel picks a free port.
        UseKestrel(0);
    }

    /// <summary>Starts the server if needed and returns its address, for example http://127.0.0.1:54321/.</summary>
    public Uri ServerAddress
    {
        get
        {
            StartServer();
            return ClientOptions.BaseAddress;
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting($"ConnectionStrings:{DatabaseSetup.ConnectionStringName}", $"Data Source={_databasePath}");
        builder.UseSetting("RateLimits:SignInPerMinute", "10000");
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
