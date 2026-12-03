using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.IntegrationTests;

/// <summary>A user can only read and change their own records.</summary>
public class SettingsIsolationTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    [Fact]
    public async Task SignedOut_CannotReadOrChangeSettings()
    {
        var client = factory.CreateBrowserClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/settings")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await client.PutAsJsonAsync("/api/settings", new UserSettingsDto(WeightUnit.Kg, DistanceUnit.Km))).StatusCode);
    }

    [Fact]
    public async Task EachUser_OnlySeesAndChangesTheirOwnSettings()
    {
        var alice = await SignedInClientAsync();
        var bob = await SignedInClientAsync();

        await PutAsync(alice, new UserSettingsDto(WeightUnit.Kg, DistanceUnit.Km));

        Assert.Equal(new UserSettingsDto(WeightUnit.Lb, DistanceUnit.Miles), await GetAsync(bob));
        Assert.Equal(new UserSettingsDto(WeightUnit.Kg, DistanceUnit.Km), await GetAsync(alice));

        await PutAsync(bob, new UserSettingsDto(WeightUnit.Lb, DistanceUnit.Km));

        Assert.Equal(new UserSettingsDto(WeightUnit.Kg, DistanceUnit.Km), await GetAsync(alice));
        Assert.Equal(new UserSettingsDto(WeightUnit.Lb, DistanceUnit.Km), await GetAsync(bob));
    }

    [Fact]
    public async Task UserIdInTheRequestBody_IsIgnored()
    {
        var alice = await SignedInClientAsync();
        var bob = await SignedInClientAsync();
        var bobId = (await bob.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me"))!.Id;

        // Alice tries to write Bob's settings by naming his user ID.
        var response = await alice.PutAsJsonAsync("/api/settings", new { userId = bobId, weightUnit = "Kg", distanceUnit = "Km" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new UserSettingsDto(WeightUnit.Lb, DistanceUnit.Miles), await GetAsync(bob));
        Assert.Equal(new UserSettingsDto(WeightUnit.Kg, DistanceUnit.Km), await GetAsync(alice));
    }

    [Fact]
    public async Task DeletingAnAccount_DeletesThatUsersSettingsOnly()
    {
        var alice = await factory.CreateUserAsync();
        var bob = await factory.CreateUserAsync();
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            db.UserSettings.AddRange(new UserSettings { UserId = alice }, new UserSettings { UserId = bob });
            await db.SaveChangesAsync();

            await db.Users.Where(u => u.Id == alice).ExecuteDeleteAsync();

            Assert.False(await db.UserSettings.AnyAsync(s => s.UserId == alice));
            Assert.True(await db.UserSettings.AnyAsync(s => s.UserId == bob));
        }
    }

    private async Task<HttpClient> SignedInClientAsync()
    {
        var client = factory.CreateBrowserClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest { Email = $"user-{Guid.NewGuid():N}@example.test", Password = "correct horse battery" });
        response.EnsureSuccessStatusCode();
        return client;
    }

    private static async Task<UserSettingsDto?> GetAsync(HttpClient client) =>
        await client.GetFromJsonAsync<UserSettingsDto>("/api/settings");

    private static async Task PutAsync(HttpClient client, UserSettingsDto settings) =>
        (await client.PutAsJsonAsync("/api/settings", settings)).EnsureSuccessStatusCode();
}
