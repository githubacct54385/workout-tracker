using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using WorkoutTracker.Api.Email;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.IntegrationTests;

/// <summary>The app with a mail server set up; sent mail is kept here instead.</summary>
public sealed class EmailAppFactory : TestAppFactory, IEmailSender
{
    public ConcurrentQueue<(string To, string Body)> Sent { get; } = new();

    public Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken)
    {
        Sent.Enqueue((to, body));
        return Task.CompletedTask;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Email:Host", "smtp.example.test");
        builder.UseSetting("Email:From", "app@example.test");
        builder.UseSetting("Email:PublicUrl", "https://workouts.example.test/");
        builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<IEmailSender>(this)));
    }
}

public class ForgotPasswordTests(EmailAppFactory factory) : IClassFixture<EmailAppFactory>
{
    private const string OldPassword = "correct horse battery";
    private const string NewPassword = "staple lantern river";

    [Fact]
    public async Task EmailedLink_SetsANewPassword_Once_AndLiftsTheLockout()
    {
        var email = await RegisterAsync();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await LogInAsync(email, "not the password");
        }

        var token = await RequestTokenAsync(email);

        Assert.Equal(HttpStatusCode.NoContent, await ResetAsync(email, token, NewPassword));
        Assert.Equal(HttpStatusCode.OK, await LogInAsync(email, NewPassword));
        Assert.Equal(HttpStatusCode.Unauthorized, await LogInAsync(email, OldPassword));
        Assert.Equal(HttpStatusCode.BadRequest, await ResetAsync(email, token, "another fine phrase"));
    }

    [Fact]
    public async Task Reset_WithAnAlteredOrSomeoneElsesToken_ChangesNothing()
    {
        var email = await RegisterAsync();
        var other = await RegisterAsync();
        var othersToken = await RequestTokenAsync(other);

        Assert.Equal(HttpStatusCode.BadRequest, await ResetAsync(email, othersToken, NewPassword));
        Assert.Equal(HttpStatusCode.BadRequest, await ResetAsync(email, "made-up", NewPassword));
        Assert.Equal(HttpStatusCode.OK, await LogInAsync(email, OldPassword));
    }

    [Fact]
    public async Task Reset_WithAnExpiredLink_ChangesNothing()
    {
        // The token is stamped with the real time, so shorten its life instead of moving the clock.
        var email = await RegisterAsync();
        var token = await RequestTokenAsync(email);
        var options = factory.Services.GetRequiredService<IOptions<DataProtectionTokenProviderOptions>>().Value;
        Assert.Equal(TimeSpan.FromHours(1), options.TokenLifespan);

        options.TokenLifespan = TimeSpan.FromTicks(-1);
        try
        {
            Assert.Equal(HttpStatusCode.BadRequest, await ResetAsync(email, token, NewPassword));
        }
        finally
        {
            options.TokenLifespan = PasswordResetService.LinkLifetime;
        }

        Assert.Equal(HttpStatusCode.OK, await LogInAsync(email, OldPassword));
    }

    [Fact]
    public async Task EmailedLink_SignsOutDevicesThatWereSignedIn()
    {
        var email = await RegisterAsync();
        var signedIn = factory.CreateBrowserClient();
        await signedIn.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = OldPassword });

        await ResetAsync(email, await RequestTokenAsync(email), NewPassword);
        factory.Clock.Advance(TimeSpan.FromMinutes(31));

        Assert.Equal(HttpStatusCode.Unauthorized, (await signedIn.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Request_UnknownEmail_GetsTheSameAnswer_AndSendsNothing()
    {
        var known = await RegisterAsync();

        Assert.Equal(HttpStatusCode.Accepted, await RequestAsync("nobody@example.test"));
        Assert.Equal(HttpStatusCode.Accepted, await RequestAsync(known));

        // Mail goes out in order, so once the second arrives the first would have too.
        await WaitForMailAsync(known);
        Assert.DoesNotContain(factory.Sent, mail => mail.To == "nobody@example.test");
    }

    [Fact]
    public async Task Request_Repeated_SendsOneEmailEveryTwoMinutes()
    {
        var email = await RegisterAsync();
        var marker = await RegisterAsync();

        await RequestAsync(email);
        await RequestAsync(email);
        await RequestAsync(marker);
        await WaitForMailAsync(marker);
        Assert.Single(factory.Sent, mail => mail.To == email);

        factory.Clock.Advance(ResetEmailCooldown.Wait);
        await RequestAsync(email);
        await WaitForMailAsync(email, count: 2);
    }

    private async Task<string> RegisterAsync()
    {
        var email = $"user-{Guid.NewGuid():N}@example.test";
        var response = await factory.CreateBrowserClient()
            .PostAsJsonAsync("/api/auth/register", new RegisterRequest { Email = email, Password = OldPassword });
        response.EnsureSuccessStatusCode();
        return email;
    }

    private async Task<HttpStatusCode> RequestAsync(string email) =>
        (await factory.CreateBrowserClient()
            .PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequest { Email = email })).StatusCode;

    private async Task<string> RequestTokenAsync(string email)
    {
        await RequestAsync(email);
        var body = await WaitForMailAsync(email);
        var link = Regex.Match(body, @"https://workouts\.example\.test/reset-password#\S+").Value;
        return Uri.UnescapeDataString(Regex.Match(link, "token=([^&]+)").Groups[1].Value);
    }

    private async Task<string> WaitForMailAsync(string to, int count = 1)
    {
        for (var attempt = 0; attempt < 500; attempt++)
        {
            var mail = factory.Sent.Where(sent => sent.To == to).ToList();
            if (mail.Count >= count)
            {
                return mail[^1].Body;
            }

            await Task.Delay(10);
        }

        throw new TimeoutException("No email arrived.");
    }

    private async Task<HttpStatusCode> ResetAsync(string email, string token, string password) =>
        (await factory.CreateBrowserClient().PostAsJsonAsync(
            "/api/auth/reset-password",
            new ResetPasswordRequest { Email = email, Token = token, NewPassword = password })).StatusCode;

    private async Task<HttpStatusCode> LogInAsync(string email, string password) =>
        (await factory.CreateBrowserClient()
            .PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = password })).StatusCode;
}

public class ForgotPasswordOffTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    [Fact]
    public async Task WithoutAMailServer_TheFeatureIsOff()
    {
        var client = factory.CreateBrowserClient();

        var status = await client.GetFromJsonAsync<ForgotPasswordStatusResponse>("/api/auth/forgot-password");
        var request = await client.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequest { Email = "a@example.test" });

        Assert.False(status?.Available);
        Assert.Equal(HttpStatusCode.NotFound, request.StatusCode);
    }
}
