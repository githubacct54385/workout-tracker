using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WorkoutTracker.Api.Commands;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;
using static WorkoutTracker.TestSupport.Authenticator;

namespace WorkoutTracker.IntegrationTests;

/// <summary>The app, keeping everything it logs.</summary>
public sealed class LoggingAppFactory : TestAppFactory, ILoggerProvider, ILogger
{
    public ConcurrentQueue<string> Logged { get; } = new();

    public ILogger CreateLogger(string categoryName) => this;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        Logged.Enqueue(formatter(state, exception));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureLogging(logging => logging.AddProvider(this));
    }
}

/// <summary>The admin account, its two-factor sign-in and the reset links it creates (#59).</summary>
public class AdminTests(LoggingAppFactory factory) : IClassFixture<LoggingAppFactory>
{
    private const string Password = "correct horse battery";
    private const string NewPassword = "staple lantern river";

    [Fact]
    public async Task Command_CreatesAnAdmin_WhoCanSignInWithACode()
    {
        var admin = await CreateAdminAsync();

        var client = factory.CreateBrowserClient();
        var password = await LogInAsync(client, admin.Email, Password);
        Assert.Equal(HttpStatusCode.Accepted, password);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/admin/accounts")).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, await CodeAsync(client, WrongCode(admin.Key)));
        Assert.Equal(HttpStatusCode.OK, await CodeAsync(client, Code(admin.Key)));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/admin/accounts")).StatusCode);
        Assert.True((await client.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me"))!.IsAdmin);

        // Still an admin after the periodic re-check of the sign-in.
        factory.Clock.Advance(TimeSpan.FromMinutes(31));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/admin/accounts")).StatusCode);
    }

    [Fact]
    public async Task Command_NeverTurnsAnOrdinaryAccountIntoAnAdmin()
    {
        var email = await RegisterAsync();

        var (exit, _) = await RunCommandAsync(email);

        Assert.Equal(1, exit);
        Assert.Equal(HttpStatusCode.OK, await LogInAsync(factory.CreateBrowserClient(), email, Password));
    }

    [Fact]
    public async Task Command_WithAWrongCode_CreatesNothing()
    {
        var email = NewEmail();

        var (exit, _) = await RunCommandAsync(email, rightCode: false);

        Assert.Equal(1, exit);
        Assert.Equal(HttpStatusCode.Unauthorized, await LogInAsync(factory.CreateBrowserClient(), email, Password));
        Assert.Equal(0, (await RunCommandAsync(email)).Exit);
    }

    [Fact]
    public async Task Command_RunAgain_ReplacesTheKeyAndRecoveryCodes()
    {
        var first = await CreateAdminAsync();

        var (exit, output) = await RunCommandAsync(first.Email);

        Assert.Equal(0, exit);
        Assert.NotEqual(first.Key, KeyIn(output));
        var client = factory.CreateBrowserClient();
        await LogInAsync(client, first.Email, Password);
        Assert.Equal(HttpStatusCode.Unauthorized, await CodeAsync(client, first.RecoveryCodes[0]));
        Assert.Equal(HttpStatusCode.OK, await CodeAsync(client, Code(KeyIn(output))));
    }

    [Fact]
    public async Task RecoveryCode_WorksOnce()
    {
        var admin = await CreateAdminAsync();
        var client = factory.CreateBrowserClient();
        await LogInAsync(client, admin.Email, Password);

        Assert.Equal(HttpStatusCode.OK, await CodeAsync(client, admin.RecoveryCodes[0]));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/admin/accounts")).StatusCode);

        var again = factory.CreateBrowserClient();
        await LogInAsync(again, admin.Email, Password);
        Assert.Equal(HttpStatusCode.Unauthorized, await CodeAsync(again, admin.RecoveryCodes[0]));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FiveWrongCodes_LockTheAccount(bool recoveryCodes)
    {
        var admin = await CreateAdminAsync();
        var client = factory.CreateBrowserClient();
        await LogInAsync(client, admin.Email, Password);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await CodeAsync(client, recoveryCodes ? "AAAAA-AAAAA" : WrongCode(admin.Key));
        }

        Assert.Equal(HttpStatusCode.Unauthorized, await CodeAsync(client, Code(admin.Key)));
        Assert.Equal(HttpStatusCode.Unauthorized, await LogInAsync(factory.CreateBrowserClient(), admin.Email, Password));
    }

    [Fact]
    public async Task EveryoneElse_GetsNotFound()
    {
        var email = await RegisterAsync();
        var user = factory.CreateBrowserClient();
        await LogInAsync(user, email, Password);

        // An admin whose two-factor setup never finished signs in with just a password.
        var unfinished = await CreateAdminAsync();
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser<Guid>>>();
            await users.SetTwoFactorEnabledAsync((await users.FindByEmailAsync(unfinished.Email))!, false);
        }

        var halfAdmin = factory.CreateBrowserClient();
        Assert.Equal(HttpStatusCode.OK, await LogInAsync(halfAdmin, unfinished.Email, Password));

        foreach (var client in new[] { factory.CreateBrowserClient(), user, halfAdmin })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/admin/accounts")).StatusCode);
            var link = await client.PostAsync($"/api/admin/accounts/{Guid.NewGuid()}/reset-link", null);
            Assert.Equal(HttpStatusCode.NotFound, link.StatusCode);
        }
    }

    [Fact]
    public async Task ResetLink_WorksOnce_AndIsNeverLogged()
    {
        var email = await RegisterAsync();
        var admin = await SignedInAdminAsync();
        var account = await AccountAsync(admin, email);

        var token = await LinkTokenAsync(admin, account.Id);

        Assert.Equal(HttpStatusCode.NoContent, await ResetAsync(email, token, NewPassword));
        Assert.Equal(HttpStatusCode.OK, await LogInAsync(factory.CreateBrowserClient(), email, NewPassword));
        Assert.Equal(HttpStatusCode.BadRequest, await ResetAsync(email, token, "another fine phrase"));
        Assert.Contains(factory.Logged, line => line.StartsWith("Reset link created at", StringComparison.Ordinal)
            && line.Contains(account.Id.ToString(), StringComparison.Ordinal));
        Assert.DoesNotContain(factory.Logged, line => line.Contains(token, StringComparison.Ordinal)
            || line.Contains(Uri.EscapeDataString(token), StringComparison.Ordinal));
    }

    [Fact]
    public async Task ResetLink_Lasts24Hours_ThenChangesNothing()
    {
        var email = await RegisterAsync();
        var admin = await SignedInAdminAsync();
        var token = await LinkTokenAsync(admin, (await AccountAsync(admin, email)).Id);
        var options = factory.Services.GetRequiredService<IOptions<HandResetTokenOptions>>().Value;
        Assert.Equal(TimeSpan.FromHours(24), options.TokenLifespan);

        // The token is stamped with the real time, so shorten its life instead of moving the clock.
        options.TokenLifespan = TimeSpan.FromTicks(-1);
        try
        {
            Assert.Equal(HttpStatusCode.BadRequest, await ResetAsync(email, token, NewPassword));
        }
        finally
        {
            options.TokenLifespan = TimeSpan.FromHours(24);
        }

        Assert.Equal(HttpStatusCode.OK, await LogInAsync(factory.CreateBrowserClient(), email, Password));
    }

    [Fact]
    public async Task AdminAccounts_AreNotListed_AndCannotGetALink()
    {
        var admin = await SignedInAdminAsync();
        var other = await CreateAdminAsync();

        var accounts = await admin.GetFromJsonAsync<List<AccountResponse>>("/api/admin/accounts");
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser<Guid>>>();
        var otherId = (await users.FindByEmailAsync(other.Email))!.Id;

        Assert.DoesNotContain(accounts!, a => a.Email == other.Email);
        var link = await admin.PostAsync($"/api/admin/accounts/{otherId}/reset-link", null);
        Assert.Equal(HttpStatusCode.NotFound, link.StatusCode);
    }

    private static string NewEmail() => $"admin-{Guid.NewGuid():N}@example.test";

    private async Task<(string Email, string Key, string[] RecoveryCodes)> CreateAdminAsync()
    {
        var email = NewEmail();
        var (exit, output) = await RunCommandAsync(email);
        Assert.True(exit == 0, output);
        var codes = Regex.Matches(output, "^  ([A-Z0-9]{5}-[A-Z0-9]{5})", RegexOptions.Multiline)
            .Select(m => m.Groups[1].Value).ToArray();
        return (email, KeyIn(output), codes);
    }

    private async Task<(int Exit, string Output)> RunCommandAsync(string email, bool rightCode = true)
    {
        using var output = new StringWriter();
        var exit = await CreateAdminCommand.RunAsync(
            factory.Services,
            [CreateAdminCommand.Name, email],
            prompt => !prompt.Contains("code", StringComparison.Ordinal) ? Password
                : rightCode ? Code(KeyIn(output.ToString())) : WrongCode(KeyIn(output.ToString())),
            output);
        return (exit, output.ToString());
    }

    private static string KeyIn(string output) => Regex.Match(output, "^  ([A-Z2-7]{16,})", RegexOptions.Multiline).Groups[1].Value;

    /// <summary>Six digits that aren't accepted now, allowing for the few steps of clock drift that are.</summary>
    private static string WrongCode(string key)
    {
        var accepted = Enumerable.Range(-4, 9).Select(step => Code(key, step)).ToHashSet();
        return Enumerable.Range(0, 100).Select(n => n.ToString("D6", System.Globalization.CultureInfo.InvariantCulture))
            .First(code => !accepted.Contains(code));
    }

    private async Task<HttpClient> SignedInAdminAsync()
    {
        var admin = await CreateAdminAsync();
        var client = factory.CreateBrowserClient();
        await LogInAsync(client, admin.Email, Password);
        Assert.Equal(HttpStatusCode.OK, await CodeAsync(client, Code(admin.Key)));
        return client;
    }

    private static async Task<AccountResponse> AccountAsync(HttpClient admin, string email) =>
        (await admin.GetFromJsonAsync<List<AccountResponse>>("/api/admin/accounts"))!.Single(a => a.Email == email);

    private static async Task<string> LinkTokenAsync(HttpClient admin, Guid id)
    {
        var response = await admin.PostAsync($"/api/admin/accounts/{id}/reset-link", null);
        var link = (await response.Content.ReadFromJsonAsync<ResetLinkResponse>())!.Path;
        return Uri.UnescapeDataString(Regex.Match(link, "token=([^&]+)").Groups[1].Value);
    }

    private async Task<string> RegisterAsync()
    {
        var email = $"user-{Guid.NewGuid():N}@example.test";
        var response = await factory.CreateBrowserClient()
            .PostAsJsonAsync("/api/auth/register", new RegisterRequest { Email = email, Password = Password });
        response.EnsureSuccessStatusCode();
        return email;
    }

    private static async Task<HttpStatusCode> LogInAsync(HttpClient client, string email, string password) =>
        (await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = password })).StatusCode;

    private static async Task<HttpStatusCode> CodeAsync(HttpClient client, string code) =>
        (await client.PostAsJsonAsync("/api/auth/login/code", new LoginCodeRequest { Code = code })).StatusCode;

    private async Task<HttpStatusCode> ResetAsync(string email, string token, string password) =>
        (await factory.CreateBrowserClient().PostAsJsonAsync(
            "/api/auth/reset-password",
            new ResetPasswordRequest { Email = email, Token = token, NewPassword = password })).StatusCode;
}
