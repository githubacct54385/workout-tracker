using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.IntegrationTests;

public class AuthTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    private const string Password = "correct horse battery";

    private static string NewEmail() => $"user-{Guid.NewGuid():N}@example.test";

    [Fact]
    public async Task Register_SignsInTheNewUser()
    {
        var client = factory.CreateBrowserClient();
        var email = NewEmail();

        var register = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { Email = email, Password = Password });

        Assert.Equal(HttpStatusCode.OK, register.StatusCode);
        var me = await client.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me");
        Assert.Equal(email, me?.Email);
    }

    [Fact]
    public async Task RegistrationStatus_IsOpenByDefault()
    {
        var status = await factory.CreateBrowserClient()
            .GetFromJsonAsync<RegistrationStatusResponse>("/api/auth/registration");

        Assert.True(status?.Open);
    }

    [Fact]
    public async Task Logout_SignsTheUserOut()
    {
        var client = factory.CreateBrowserClient();
        await RegisterAsync(client, NewEmail());

        var logout = await client.PostAsync("/api/auth/logout", null);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Login_WithCorrectPassword_SignsIn()
    {
        var email = NewEmail();
        await RegisterAsync(factory.CreateBrowserClient(), email);
        var client = factory.CreateBrowserClient();

        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = Password });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Login_WrongPasswordAndUnknownEmail_GiveTheSameAnswer()
    {
        var email = NewEmail();
        await RegisterAsync(factory.CreateBrowserClient(), email);
        var client = factory.CreateBrowserClient();

        var wrongPassword = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = "wrong password!" });
        var unknownEmail = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = NewEmail(), Password = Password });

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal(await wrongPassword.Content.ReadAsStringAsync(), await unknownEmail.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Login_FiveFailures_LockTheAccount()
    {
        var email = NewEmail();
        await RegisterAsync(factory.CreateBrowserClient(), email);
        var client = factory.CreateBrowserClient();

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = "wrong password!" });
        }

        var correctPassword = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = Password });

        Assert.Equal(HttpStatusCode.Unauthorized, correctPassword.StatusCode);
    }

    [Fact]
    public async Task Register_DuplicateEmail_IsRejected()
    {
        var email = NewEmail();
        await RegisterAsync(factory.CreateBrowserClient(), email);

        var again = await factory.CreateBrowserClient()
            .PostAsJsonAsync("/api/auth/register", new RegisterRequest { Email = email, Password = Password });

        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
    }

    [Theory]
    [InlineData("ninechars", HttpStatusCode.BadRequest)]
    [InlineData("tenletters", HttpStatusCode.OK)]
    public async Task Register_NeedsTenCharactersAndNoCharacterMix(string password, HttpStatusCode expected)
    {
        var response = await factory.CreateBrowserClient()
            .PostAsJsonAsync("/api/auth/register", new RegisterRequest { Email = NewEmail(), Password = password });

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Password_IsStoredOnlyAsAHash()
    {
        var email = NewEmail();
        await RegisterAsync(factory.CreateBrowserClient(), email);

        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser<Guid>>>();
        var user = await users.Users.AsNoTracking().SingleAsync(u => u.Email == email);

        Assert.False(string.IsNullOrEmpty(user.PasswordHash));
        Assert.DoesNotContain(Password, user.PasswordHash);
        Assert.True(await users.CheckPasswordAsync(user, Password));
    }

    [Fact]
    public async Task SignInCookie_IsHttpOnlySecureStrictAndLastsThirtyDays()
    {
        var response = await factory.CreateBrowserClient()
            .PostAsJsonAsync("/api/auth/register", new RegisterRequest { Email = NewEmail(), Password = Password });

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("WorkoutTracker.Auth=", StringComparison.Ordinal));
        var parts = cookie.Split(';', StringSplitOptions.TrimEntries).Select(p => p.ToLowerInvariant()).ToList();
        Assert.Contains("httponly", parts);
        Assert.Contains("secure", parts);
        Assert.Contains("samesite=strict", parts);

        var expires = DateTimeOffset.Parse(
            parts.Single(p => p.StartsWith("expires=", StringComparison.Ordinal))["expires=".Length..],
            CultureInfo.InvariantCulture);
        Assert.InRange(expires, DateTimeOffset.UtcNow.AddDays(29), DateTimeOffset.UtcNow.AddDays(31));
    }

    private static async Task RegisterAsync(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { Email = email, Password = Password });
        response.EnsureSuccessStatusCode();
    }
}
