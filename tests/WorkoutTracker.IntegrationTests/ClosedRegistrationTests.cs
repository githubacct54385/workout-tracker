using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.IntegrationTests;

/// <summary>The app with sign-ups closed, as on the staging site.</summary>
public sealed class ClosedRegistrationAppFactory : TestAppFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Registration:Open", "false");
    }
}

public class ClosedRegistrationTests(ClosedRegistrationAppFactory factory) : IClassFixture<ClosedRegistrationAppFactory>
{
    private const string Password = "correct horse battery";

    [Fact]
    public async Task RegistrationStatus_SaysClosed()
    {
        var status = await factory.CreateBrowserClient()
            .GetFromJsonAsync<RegistrationStatusResponse>("/api/auth/registration");

        Assert.False(status?.Open);
    }

    [Fact]
    public async Task Register_IsRefused_AndCreatesNoAccount()
    {
        var client = factory.CreateBrowserClient();
        var email = $"user-{Guid.NewGuid():N}@example.test";

        var register = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { Email = email, Password = Password });

        Assert.Equal(HttpStatusCode.Forbidden, register.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser<Guid>>>();
        Assert.Null(await users.FindByEmailAsync(email));
    }

    [Fact]
    public async Task InviteCode_LetsOneFriendSignUp_Once()
    {
        var code = await CreateCodeAsync();

        // Typed without the dashes and in lower case.
        var (first, firstEmail) = await RegisterAsync(code.Replace("-", " ", StringComparison.Ordinal).ToLowerInvariant());
        var (second, secondEmail) = await RegisterAsync(code);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, second.StatusCode);
        Assert.True(await ExistsAsync(firstEmail));
        Assert.False(await ExistsAsync(secondEmail));
        Assert.Equal(InviteStatus.Used, (await InvitesAsync())[0].Status);
    }

    [Fact]
    public async Task WrongExpiredOrDeletedCode_CreatesNothing()
    {
        var expired = await CreateCodeAsync();
        factory.Clock.Advance(TimeSpan.FromDays(7));
        var deleted = await CreateCodeAsync();
        var list = await InvitesAsync();
        using (var scope = factory.Services.CreateScope())
        {
            var invites = scope.ServiceProvider.GetRequiredService<InviteService>();
            Assert.True(await invites.DeleteAsync(list[0].Id, CancellationToken.None));
        }

        Assert.Equal(InviteStatus.Expired, list[1].Status);
        foreach (var code in new[] { "AAAA-AAAA-AAAA", expired, deleted })
        {
            var (response, email) = await RegisterAsync(code);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.False(await ExistsAsync(email));
        }
    }

    [Fact]
    public async Task RefusedPassword_LeavesTheCodeUnused()
    {
        var code = await CreateCodeAsync();
        var (_, taken) = await RegisterAsync(await CreateCodeAsync());

        var (refused, _) = await RegisterAsync(code, taken);
        var (accepted, _) = await RegisterAsync(code);

        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
    }

    [Fact]
    public async Task UsedCode_CannotBeDeleted_AndStaysUsedWhenTheAccountIsDeleted()
    {
        var (_, email) = await RegisterAsync(await CreateCodeAsync());
        var id = (await InvitesAsync())[0].Id;
        using (var scope = factory.Services.CreateScope())
        {
            var invites = scope.ServiceProvider.GetRequiredService<InviteService>();
            Assert.False(await invites.DeleteAsync(id, CancellationToken.None));
            var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser<Guid>>>();
            Assert.True((await users.DeleteAsync((await users.FindByEmailAsync(email))!)).Succeeded);
        }

        Assert.Equal(InviteStatus.Used, (await InvitesAsync()).Single(i => i.Id == id).Status);
    }

    [Fact]
    public async Task OnlyAHashOfTheCodeIsKept()
    {
        var code = await CreateCodeAsync();

        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var plain = code.Replace("-", string.Empty, StringComparison.Ordinal);
            Assert.DoesNotContain(db.InviteCodes.ToList(), c => c.CodeHash == plain || c.CodeHash == code);
        }
    }

    [Fact]
    public async Task Invites_AreHiddenFromEveryoneButTheAdmin()
    {
        var (response, email) = await RegisterAsync(await CreateCodeAsync());
        response.EnsureSuccessStatusCode();
        var user = factory.CreateBrowserClient();
        await user.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = Password });

        foreach (var client in new[] { factory.CreateBrowserClient(), user })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/admin/invites")).StatusCode);
            var create = await client.PostAsJsonAsync("/api/admin/invites", new CreateInviteRequest());
            Assert.Equal(HttpStatusCode.NotFound, create.StatusCode);
            var delete = await client.DeleteAsync($"/api/admin/invites/{Guid.NewGuid()}");
            Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        }
    }

    private async Task<string> CreateCodeAsync()
    {
        // A tick apart, so the newest is always listed first.
        factory.Clock.Advance(TimeSpan.FromSeconds(1));
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<InviteService>().CreateAsync("Sam", CancellationToken.None);
    }

    private async Task<IReadOnlyList<InviteResponse>> InvitesAsync()
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<InviteService>().ListAsync(CancellationToken.None);
    }

    private async Task<(HttpResponseMessage Response, string Email)> RegisterAsync(string code, string? email = null)
    {
        email ??= $"user-{Guid.NewGuid():N}@example.test";
        var response = await factory.CreateBrowserClient().PostAsJsonAsync(
            "/api/auth/register", new RegisterRequest { Email = email, Password = Password, InviteCode = code });
        return (response, email);
    }

    private async Task<bool> ExistsAsync(string email)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser<Guid>>>();
        return await users.FindByEmailAsync(email) is not null;
    }

    [Fact]
    public async Task ExistingAccount_CanStillLogIn()
    {
        var email = $"user-{Guid.NewGuid():N}@example.test";
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser<Guid>>>();
            var created = await users.CreateAsync(new IdentityUser<Guid> { UserName = email, Email = email }, Password);
            Assert.True(created.Succeeded);
        }

        var client = factory.CreateBrowserClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = Password });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);
    }
}
