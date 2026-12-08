using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.IntegrationTests;

/// <summary>The app allowing three sign-in attempts a minute, optionally as if on Fly.io.</summary>
public sealed class LimitedAppFactory(bool onFly) : TestAppFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("RateLimits:SignInPerMinute", "3");
        builder.UseSetting("FLY_APP_NAME", onFly ? "workouts" : "");
    }
}

/// <summary>The per-visitor limit on sign-in attempts (#59).</summary>
public class SignInRateLimitTests
{
    [Theory]
    [InlineData("/api/auth/login")]
    [InlineData("/api/auth/login/code")]
    public async Task OneVisitor_IsStoppedAfterTheLimit(string path)
    {
        using var factory = new LimitedAppFactory(onFly: false);
        var client = factory.CreateBrowserClient();

        for (var attempt = 0; attempt < 3; attempt++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, await TryAsync(client, path));
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, await TryAsync(client, path));
    }

    [Fact]
    public async Task SignUpAttempts_AreLimitedToo()
    {
        using var factory = new LimitedAppFactory(onFly: false);
        var client = factory.CreateBrowserClient();
        var request = new RegisterRequest { Email = "a@example.test", Password = "short", InviteCode = "AAAA" };

        for (var attempt = 0; attempt < 3; attempt++)
        {
            await client.PostAsJsonAsync("/api/auth/register", request);
        }

        var refused = await client.PostAsJsonAsync("/api/auth/register", request);
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
    }

    [Theory]
    [InlineData(true, HttpStatusCode.Unauthorized)]
    [InlineData(false, HttpStatusCode.TooManyRequests)]
    public async Task VisitorsAreToldApartByFlysHeader_OnlyOnFly(bool onFly, HttpStatusCode secondVisitor)
    {
        using var factory = new LimitedAppFactory(onFly);
        var client = factory.CreateBrowserClient();
        for (var attempt = 0; attempt < 3; attempt++)
        {
            await TryAsync(client, "/api/auth/login", "203.0.113.1");
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, await TryAsync(client, "/api/auth/login", "203.0.113.1"));
        Assert.Equal(secondVisitor, await TryAsync(client, "/api/auth/login", "203.0.113.2"));
    }

    private static async Task<HttpStatusCode> TryAsync(HttpClient client, string path, string? visitor = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Content = path.EndsWith("code", StringComparison.Ordinal)
            ? JsonContent.Create(new LoginCodeRequest { Code = "000000" })
            : JsonContent.Create(new LoginRequest { Email = "nobody@example.test", Password = "not the password" });
        if (visitor is not null)
        {
            request.Headers.Add("Fly-Client-IP", visitor);
        }

        return (await client.SendAsync(request)).StatusCode;
    }
}
