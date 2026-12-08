using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.IntegrationTests;

public class DeleteAccountTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    private const string Password = "correct horse battery";

    [Fact]
    public async Task Deleting_RemovesEverythingOfTheirs_AndNothingElse()
    {
        var (leaving, leavingEmail) = await UserWithDataAsync();
        var (staying, _) = await UserWithDataAsync();
        var leavingId = (await leaving.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me"))!.Id;
        var stayingId = (await staying.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me"))!.Id;
        var pending = await AddSubmissionAsync(leavingId, ExerciseStatus.Pending);
        var approved = await AddSubmissionAsync(leavingId, ExerciseStatus.Approved);
        var theirs = await AddSubmissionAsync(stayingId, ExerciseStatus.Pending);
        var inviteId = Guid.NewGuid();
        var (inviteScope, invites) = factory.CreateDbContext();
        using (inviteScope)
        {
            invites.InviteCodes.Add(new InviteCode { Id = inviteId, CodeHash = $"{inviteId:N}", Note = "For Sam", UsedAt = factory.Clock.GetUtcNow(), UsedByUserId = leavingId });
            await invites.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.NoContent, (await DeleteAsync(leaving, Password)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await leaving.GetAsync(new Uri("/api/auth/me", UriKind.Relative))).StatusCode);
        var login = await factory.CreateBrowserClient().PostAsJsonAsync(
            "/api/auth/login", new LoginRequest { Email = leavingEmail, Password = Password });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);

        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            Assert.False(await db.Users.AnyAsync(u => u.Id == leavingId));
            var invite = await db.InviteCodes.SingleAsync(c => c.Id == inviteId);
            Assert.Null(invite.Note);
            Assert.NotNull(invite.UsedAt);
            Assert.Equal((0, 0, 0, 0), await CountsAsync(db, leavingId));
            Assert.Equal((1, 1, 1, 1), await CountsAsync(db, stayingId));
            var exercises = await db.Exercises.Where(e => e.Id == pending || e.Id == approved || e.Id == theirs)
                .Select(e => e.Id).ToListAsync();
            Assert.Equal(new[] { approved, theirs }.Order(), exercises.Order());
            Assert.Equal(1, await db.ExerciseSubmissions.CountAsync(s => s.SubmittedByUserId == stayingId));
            Assert.False(await db.ExerciseSubmissions.AnyAsync(s => s.SubmittedByUserId == leavingId));
        }
    }

    [Fact]
    public async Task AWrongPassword_DeletesNothing()
    {
        var (client, _) = await UserWithDataAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await DeleteAsync(client, "not the password")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(new Uri("/api/auth/me", UriKind.Relative))).StatusCode);
    }

    [Fact]
    public async Task TheAdminAccount_CannotBeDeleted()
    {
        var (client, email) = await UserWithDataAsync();
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser<Guid>>>();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            await roles.CreateAsync(new IdentityRole<Guid>(AdminAccess.Role));
            await users.AddToRoleAsync((await users.FindByEmailAsync(email))!, AdminAccess.Role);
        }

        Assert.Equal(HttpStatusCode.BadRequest, (await DeleteAsync(client, Password)).StatusCode);
    }

    [Fact]
    public async Task SignedOut_CannotDelete() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await DeleteAsync(factory.CreateBrowserClient(), Password)).StatusCode);

    [Fact]
    public async Task TheDownload_HoldsOnlyYourOwnData()
    {
        var (mine, myEmail) = await UserWithDataAsync();
        var (_, otherEmail) = await UserWithDataAsync();

        using var response = await mine.GetAsync(new Uri("/api/export", UriKind.Relative));
        var text = await response.Content.ReadAsStringAsync();
        var data = JsonDocument.Parse(text).RootElement;

        Assert.Equal("attachment", response.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal(myEmail, data.GetProperty("email").GetString());
        Assert.Equal("Kg", data.GetProperty("weightUnit").GetString());
        Assert.Equal(1, data.GetProperty("plans").GetArrayLength());
        Assert.Equal(1, data.GetProperty("workouts").GetArrayLength());
        Assert.Equal(1, data.GetProperty("cardio").GetArrayLength());
        Assert.Equal(1, data.GetProperty("swaps").GetArrayLength());
        Assert.DoesNotContain(otherEmail, text, StringComparison.Ordinal);
        Assert.DoesNotContain("password", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SignedOut_CannotDownload() =>
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await factory.CreateBrowserClient().GetAsync(new Uri("/api/export", UriKind.Relative))).StatusCode);

    private static Task<HttpResponseMessage> DeleteAsync(HttpClient client, string password) =>
        client.PostAsJsonAsync("/api/auth/delete-account", new DeleteAccountRequest { Password = password });

    private static async Task<(int Settings, int Plans, int Sets, int Cardio)> CountsAsync(
        Api.Data.AppDbContext db, Guid userId) =>
        (await db.UserSettings.CountAsync(x => x.UserId == userId),
            await db.WorkoutPlans.CountAsync(x => x.UserId == userId),
            await db.SetLogs.CountAsync(x => x.UserId == userId),
            await db.CardioEntries.CountAsync(x => x.UserId == userId));

    /// <summary>A new signed-in user with units, a plan, a logged set and a run.</summary>
    private async Task<(HttpClient Client, string Email)> UserWithDataAsync()
    {
        var client = factory.CreateBrowserClient();
        var email = $"delete-{Guid.NewGuid():N}@example.test";
        var registered = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { Email = email, Password = Password });
        registered.EnsureSuccessStatusCode();
        var id = (await registered.Content.ReadFromJsonAsync<CurrentUserResponse>())!.Id;

        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var exerciseId = await db.Exercises.Select(e => e.Id).FirstAsync();
            var planned = new PlannedExercise { Id = Guid.NewGuid(), ExerciseId = exerciseId, Order = 1, Sets = 3, Reps = 10 };
            var day = new PlanDay { Id = Guid.NewGuid(), DayOfWeek = DayOfWeek.Monday, Name = "Full body", Exercises = [planned] };
            db.UserSettings.Add(new UserSettings { UserId = id, WeightUnit = WeightUnit.Kg });
            db.WorkoutPlans.Add(new WorkoutPlan { Id = Guid.NewGuid(), UserId = id, DaysPerWeek = 1, StartsOn = factory.Today, Days = [day] });
            var session = new WorkoutSession { Id = Guid.NewGuid(), UserId = id, Date = factory.Today, PlanDayId = day.Id };
            session.SetLogs.Add(new SetLog { Id = Guid.NewGuid(), UserId = id, ExerciseId = exerciseId, PlannedExerciseId = planned.Id, SetNumber = 1, Reps = 10 });
            db.WorkoutSessions.Add(session);
            db.ExerciseSwaps.Add(new ExerciseSwap { Id = Guid.NewGuid(), UserId = id, Date = factory.Today, PlannedExerciseId = planned.Id, ExerciseId = exerciseId });
            db.CardioEntries.Add(new CardioEntry { Id = Guid.NewGuid(), UserId = id, Date = factory.Today, DurationMinutes = 20 });
            await db.SaveChangesAsync();
        }

        return (client, email);
    }

    private async Task<Guid> AddSubmissionAsync(Guid userId, ExerciseStatus status)
    {
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var exercise = new Exercise { Id = Guid.NewGuid(), Name = $"Curl {Guid.NewGuid():N}", Status = status };
            db.Exercises.Add(exercise);
            db.ExerciseSubmissions.Add(new ExerciseSubmission { Id = Guid.NewGuid(), ExerciseId = exercise.Id, SubmittedByUserId = userId });
            await db.SaveChangesAsync();
            return exercise.Id;
        }
    }
}
