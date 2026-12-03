using Microsoft.EntityFrameworkCore;

namespace WorkoutTracker.Api.Data;

public static class DatabaseSetup
{
    public const string ConnectionStringName = "Default";

    /// <summary>
    /// Registers <see cref="AppDbContext"/> with SQLite. The connection string
    /// comes from configuration, normally the ConnectionStrings__Default
    /// environment variable; it is never stored in committed files.
    /// </summary>
    public static IServiceCollection AddAppDatabase(this IServiceCollection services) =>
        services.AddDbContext<AppDbContext>((provider, options) =>
            options.UseSqlite(GetConnectionString(provider.GetRequiredService<IConfiguration>())));

    /// <summary>Applies any pending migrations. Runs once when the app starts.</summary>
    public static void MigrateDatabase(this WebApplication app)
    {
        // Fail at startup, not on the first request, when the setting is missing.
        GetConnectionString(app.Configuration);

        using var scope = app.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
    }

    private static string GetConnectionString(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"The database connection string is not set. Set the ConnectionStrings__{ConnectionStringName} " +
                "environment variable, for example: ConnectionStrings__Default=\"Data Source=workouttracker.db\".");
        }

        return connectionString;
    }
}
