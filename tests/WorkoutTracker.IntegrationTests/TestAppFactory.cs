using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using WorkoutTracker.Api.Data;

namespace WorkoutTracker.IntegrationTests;

/// <summary>
/// Starts the API against its own empty SQLite file, so the startup migration
/// runs on a clean database for every test class. The file is deleted afterwards.
/// </summary>
public class TestAppFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"workouttracker-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting($"ConnectionStrings:{DatabaseSetup.ConnectionStringName}", $"Data Source={_databasePath}");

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
