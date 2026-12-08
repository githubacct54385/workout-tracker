using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using WorkoutTracker.Api.Commands;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;
using static WorkoutTracker.TestSupport.Authenticator;

namespace WorkoutTracker.IntegrationTests;

/// <summary>Exercises users submit, and the admin's review of them (#24).</summary>
public class SubmissionTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    private const string Password = "correct horse battery";
    private const string Path = "/api/exercises/submissions";

    [Fact]
    public async Task Pending_IsSeenOnlyByWhoeverSentIt_AndIsNotInTheLibrary()
    {
        var sender = await UserAsync();
        var other = await UserAsync();
        var name = NewName();

        Assert.Equal(HttpStatusCode.NoContent, (await SubmitAsync(sender, Details(name))).StatusCode);

        var mine = Assert.Single(await MineAsync(sender));
        Assert.Equal((name, ExerciseStatus.Pending), (mine.Name, mine.Status));
        Assert.Empty(await MineAsync(other));
        Assert.DoesNotContain(await LibraryAsync(other), e => e.Name == name);
        Assert.DoesNotContain(await LibraryAsync(sender), e => e.Name == name);
    }

    [Fact]
    public async Task Approved_WithTheAdminsFixes_IsInEveryonesLibrary()
    {
        var sender = await UserAsync();
        var admin = await AdminAsync();
        var name = NewName();
        await SubmitAsync(sender, Details(name));
        var id = (await PendingAsync(admin)).Single(p => p.Submission.Name == name).Submission.Id;

        var fix = new ApproveSubmissionRequest
        {
            Name = name + " fixed",
            Description = "Curl with palms facing each other.",
            MuscleGroup = MuscleGroup.Forearms,
            HelperMuscles = [MuscleGroup.Biceps, MuscleGroup.Forearms],
            Equipment = [Equipment.Dumbbell, Equipment.Bench],
            Note = "Moved to forearms.",
        };
        var approve = await admin.PostAsJsonAsync($"/api/admin/submissions/{id}/approve", fix, ApiJson.Options);

        Assert.Equal(HttpStatusCode.NoContent, approve.StatusCode);
        var added = (await LibraryAsync(await UserAsync())).Single(e => e.Name == fix.Name);
        Assert.Equal(MuscleGroup.Forearms, added.MuscleGroup);
        Assert.Equal([MuscleGroup.Biceps], added.HelperMuscles);
        Assert.Equal([Equipment.Dumbbell, Equipment.Bench], added.Equipment);
        var mine = Assert.Single(await MineAsync(sender));
        Assert.Equal((ExerciseStatus.Approved, "Moved to forearms."), (mine.Status, mine.Note));
        Assert.DoesNotContain(await PendingAsync(admin), p => p.Submission.Id == id);
    }

    [Fact]
    public async Task Rejected_StaysVisibleToTheSenderWithTheNote_AndCannotBeReviewedAgain()
    {
        var sender = await UserAsync();
        var admin = await AdminAsync();
        var name = NewName();
        await SubmitAsync(sender, Details(name));
        var id = (await PendingAsync(admin)).Single(p => p.Submission.Name == name).Submission.Id;

        var reject = await admin.PostAsJsonAsync($"/api/admin/submissions/{id}/reject", new RejectSubmissionRequest { Note = "Same as a curl." });
        var again = await admin.PostAsJsonAsync($"/api/admin/submissions/{id}/reject", new RejectSubmissionRequest());

        Assert.Equal(HttpStatusCode.NoContent, reject.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        var mine = Assert.Single(await MineAsync(sender));
        Assert.Equal((ExerciseStatus.Rejected, "Same as a curl."), (mine.Status, mine.Note));
        Assert.DoesNotContain(await LibraryAsync(sender), e => e.Name == name);
    }

    [Fact]
    public async Task OnlyTheAdminCanSeeOrReviewWhatIsWaiting()
    {
        var user = await UserAsync();

        foreach (var client in new[] { factory.CreateBrowserClient(), user })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/admin/submissions")).StatusCode);
            var approve = await client.PostAsJsonAsync($"/api/admin/submissions/{Guid.NewGuid()}/approve", Details("Anything"), ApiJson.Options);
            Assert.Equal(HttpStatusCode.NotFound, approve.StatusCode);
            var reject = await client.PostAsJsonAsync($"/api/admin/submissions/{Guid.NewGuid()}/reject", new RejectSubmissionRequest());
            Assert.Equal(HttpStatusCode.NotFound, reject.StatusCode);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await SubmitAsync(factory.CreateBrowserClient(), Details(NewName()))).StatusCode);
    }

    [Fact]
    public async Task BadDetails_AreRefused()
    {
        var user = await UserAsync();
        ExerciseDetails[] bad =
        [
            Details("ab"),
            Details("   a   "),
            Details(new string('a', ExerciseDetails.NameLength + 1)),
            Details("push-up"),
            With(Details(NewName()), d => d.Description = ""),
            With(Details(NewName()), d => d.MuscleGroup = null),
            With(Details(NewName()), d => d.MuscleGroup = (MuscleGroup)99),
            With(Details(NewName()), d => d.HelperMuscles = [MuscleGroup.FullBody]),
            With(Details(NewName()), d => d.Equipment = [(Equipment)99]),
        ];

        foreach (var details in bad)
        {
            var response = await user.PostAsJsonAsync(Path, details);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        Assert.Empty(await MineAsync(user));
    }

    [Fact]
    public async Task OnePerson_CanHaveFiveWaiting()
    {
        var user = await UserAsync();
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.NoContent, (await SubmitAsync(user, Details(NewName()))).StatusCode);
        }

        Assert.Equal(HttpStatusCode.BadRequest, (await SubmitAsync(user, Details(NewName()))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SubmitAsync(await UserAsync(), Details(NewName()))).StatusCode);
    }

    private static string NewName() => $"Curl {Guid.NewGuid():N}";

    private static ExerciseDetails Details(string name) => new()
    {
        Name = name,
        Description = "Curl the weights up.",
        MuscleGroup = MuscleGroup.Biceps,
        Equipment = [Equipment.Dumbbell],
    };

    private static ExerciseDetails With(ExerciseDetails details, Action<ExerciseDetails> change)
    {
        change(details);
        return details;
    }

    private static Task<HttpResponseMessage> SubmitAsync(HttpClient client, ExerciseDetails details) =>
        client.PostAsJsonAsync(Path, details, ApiJson.Options);

    private static async Task<List<SubmissionResponse>> MineAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<List<SubmissionResponse>>(Path, ApiJson.Options))!;

    private static async Task<List<ExerciseDto>> LibraryAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<List<ExerciseDto>>("/api/exercises", ApiJson.Options))!;

    private static async Task<List<PendingSubmissionResponse>> PendingAsync(HttpClient admin) =>
        (await admin.GetFromJsonAsync<List<PendingSubmissionResponse>>("/api/admin/submissions", ApiJson.Options))!;

    private async Task<HttpClient> UserAsync()
    {
        var client = factory.CreateBrowserClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/register", new RegisterRequest { Email = $"user-{Guid.NewGuid():N}@example.test", Password = Password });
        response.EnsureSuccessStatusCode();
        return client;
    }

    private async Task<HttpClient> AdminAsync()
    {
        var email = $"admin-{Guid.NewGuid():N}@example.test";
        using var output = new StringWriter();
        string Key() => Regex.Match(output.ToString(), "^  ([A-Z2-7]{16,})", RegexOptions.Multiline).Groups[1].Value;
        var exit = await CreateAdminCommand.RunAsync(
            factory.Services,
            [CreateAdminCommand.Name, email],
            prompt => prompt.Contains("code", StringComparison.Ordinal) ? Code(Key()) : Password,
            output);
        Assert.Equal(0, exit);

        var client = factory.CreateBrowserClient();
        await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = Password });
        var signedIn = await client.PostAsJsonAsync("/api/auth/login/code", new LoginCodeRequest { Code = Code(Key()) });
        signedIn.EnsureSuccessStatusCode();
        return client;
    }
}
