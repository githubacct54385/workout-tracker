using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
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
