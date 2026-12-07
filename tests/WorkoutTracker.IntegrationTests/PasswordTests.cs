using System.Net;
using System.Net.Http.Json;
using WorkoutTracker.Api.Commands;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.IntegrationTests;

public class PasswordTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    private const string OldPassword = "correct horse battery";
    private const string NewPassword = "staple lantern river";

    [Fact]
    public async Task Change_OnlyTheNewPasswordWorks_AndThisDeviceStaysSignedIn()
    {
        var (client, email) = await RegisterAsync();

        var change = await ChangeAsync(client, OldPassword, NewPassword);

        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await LogInAsync(email, OldPassword));
        Assert.Equal(HttpStatusCode.OK, await LogInAsync(email, NewPassword));
    }

    [Theory]
    [InlineData("not the password", NewPassword)]
    [InlineData(OldPassword, "short")]
    public async Task Change_Refused_KeepsTheOldPassword(string current, string replacement)
    {
        var (client, email) = await RegisterAsync();

        var change = await ChangeAsync(client, current, replacement);

        Assert.Equal(HttpStatusCode.BadRequest, change.StatusCode);
        Assert.Equal(HttpStatusCode.OK, await LogInAsync(email, OldPassword));
    }

    [Fact]
    public async Task Change_FiveWrongCurrentPasswords_LockTheAccount()
    {
        var (client, email) = await RegisterAsync();

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await ChangeAsync(client, "not the password", NewPassword);
        }

        Assert.Equal(HttpStatusCode.BadRequest, (await ChangeAsync(client, OldPassword, NewPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await LogInAsync(email, OldPassword));
    }

    [Fact]
    public async Task Change_SignedOut_IsRefused()
    {
        var change = await ChangeAsync(factory.CreateBrowserClient(), OldPassword, NewPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, change.StatusCode);
    }

    [Fact]
    public async Task Reset_SetsTheNewPassword_LiftsTheLockout_AndLeavesOtherAccountsAlone()
    {
        var (_, email) = await RegisterAsync();
        var (_, otherEmail) = await RegisterAsync();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await LogInAsync(email, "not the password");
        }

        var (exitCode, output) = await ResetAsync(email, NewPassword, NewPassword);

        Assert.Equal(0, exitCode);
        Assert.DoesNotContain(NewPassword, output);
        Assert.Equal(HttpStatusCode.OK, await LogInAsync(email, NewPassword));
        Assert.Equal(HttpStatusCode.Unauthorized, await LogInAsync(email, OldPassword));
        Assert.Equal(HttpStatusCode.OK, await LogInAsync(otherEmail, OldPassword));
    }

    [Fact]
    public async Task Reset_SignsOutDevicesThatWereSignedIn()
    {
        var (client, email) = await RegisterAsync();

        await ResetAsync(email, NewPassword, NewPassword);
        factory.Clock.Advance(TimeSpan.FromMinutes(31));

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Theory]
    [InlineData(NewPassword, "something else entirely")]
    [InlineData("short", "short")]
    public async Task Reset_Refused_KeepsTheOldPassword(string first, string second)
    {
        var (_, email) = await RegisterAsync();

        var (exitCode, _) = await ResetAsync(email, first, second);

        Assert.Equal(1, exitCode);
        Assert.Equal(HttpStatusCode.OK, await LogInAsync(email, OldPassword));
    }

    [Fact]
    public async Task Reset_UnknownEmail_Fails()
    {
        var (exitCode, output) = await ResetAsync("nobody@example.test", NewPassword, NewPassword);

        Assert.Equal(1, exitCode);
        Assert.Contains("No account has that email.", output);
    }

    private async Task<(HttpClient Client, string Email)> RegisterAsync()
    {
        var client = factory.CreateBrowserClient();
        var email = $"user-{Guid.NewGuid():N}@example.test";
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { Email = email, Password = OldPassword });
        response.EnsureSuccessStatusCode();
        return (client, email);
    }

    private static Task<HttpResponseMessage> ChangeAsync(HttpClient client, string current, string replacement) =>
        client.PostAsJsonAsync("/api/auth/password", new ChangePasswordRequest { CurrentPassword = current, NewPassword = replacement });

    private async Task<HttpStatusCode> LogInAsync(string email, string password) =>
        (await factory.CreateBrowserClient()
            .PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = password })).StatusCode;

    private async Task<(int ExitCode, string Output)> ResetAsync(string email, string first, string second)
    {
        var typed = new Queue<string>([first, second]);
        using var output = new StringWriter();
        var exitCode = await ResetPasswordCommand.RunAsync(
            factory.Services, [ResetPasswordCommand.Name, email], _ => typed.Dequeue(), output);
        return (exitCode, output.ToString());
    }
}
