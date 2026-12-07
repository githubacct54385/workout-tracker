using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using WorkoutTracker.Api.Data;

namespace WorkoutTracker.BrowserTests;

/// <summary>
/// One running app and one headless Chromium, shared by the tests in a class.
/// Each test gets its own browser context (its own cookies) from <see cref="NewPageAsync"/>.
/// </summary>
/// <remarks>
/// Chromium must be installed first; see "Testing" in the README.
/// </remarks>
public sealed class BrowserFixture : IAsyncLifetime, IDisposable
{
    private readonly BrowserAppFactory _app = new();
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    public async Task InitializeAsync()
    {
        // The first load of the Blazor WebAssembly app can take a few seconds on a CI runner.
        Assertions.SetDefaultExpectTimeout(15_000);

        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
    }

    public async Task<IPage> NewPageAsync()
    {
        var context = await _browser!.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = _app.ServerAddress.ToString(),

            // The PWA's service worker is not under test, and it may fail to
            // register in some environments. Blocking it keeps every run the same.
            ServiceWorkers = ServiceWorkerPolicy.Block,
        });
        context.SetDefaultTimeout(15_000);
        return await context.NewPageAsync();
    }

    /// <summary>
    /// Changes the app's database directly, for what the pages can't do, such
    /// as adding a workout on an earlier day.
    /// </summary>
    public async Task WithDatabaseAsync(Func<AppDbContext, Task> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        using var scope = _app.Services.CreateScope();
        await change(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    /// <summary>The token an emailed reset link would carry.</summary>
    public async Task<string> CreateResetTokenAsync(string email)
    {
        using var scope = _app.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser<Guid>>>();
        var user = await users.FindByEmailAsync(email);
        return await users.GeneratePasswordResetTokenAsync(user!);
    }

    public async Task DisposeAsync()
    {
        if (_browser is not null)
        {
            await _browser.DisposeAsync();
        }

        _playwright?.Dispose();
    }

    // xUnit calls this after DisposeAsync.
    public void Dispose() => _app.Dispose();
}
