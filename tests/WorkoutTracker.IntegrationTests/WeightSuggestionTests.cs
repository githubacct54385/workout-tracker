using System.Net;
using System.Net.Http.Json;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;
using WorkoutTracker.Shared.Units;

namespace WorkoutTracker.IntegrationTests;

/// <summary>
/// Weight suggestions on today's workout, GET /api/today (#27). Earlier
/// sessions can't be logged through the API (it only logs today), so they are
/// inserted straight into the database. Every test signs up new users and
/// trains today, so tests can share the factory's clock.
/// </summary>
public class WeightSuggestionTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    private static readonly int[] EveryRep = [12, 12, 12, 12];
    private static readonly int[] MissedReps = [12, 10, 9, 8];

    [Fact]
    public async Task EveryRepLastTime_SuggestsTheSmallAndBiggerStep()
    {
        var user = await SignUpWithPlanAsync();
        var exercise = user.Weighted;
        await InsertSessionAsync(user.Id, DaysAgo(2), exercise, 20m, EveryRep);

        var today = await GetTodayExerciseAsync(user.Client, exercise);

        Assert.Equal(new WeightSuggestionDto(20m, 12, 22.5m, 25m, null, null, 0, false), today.Suggestion);
        Assert.False(today.MissedRepsLastTime);
        Assert.Equal(20m, today.WeightLb);
    }

    [Fact]
    public async Task Kilograms_TheStepsAreRoundKgNumbers()
    {
        var user = await SignUpWithPlanAsync();
        await PutUnitAsync(user.Client, WeightUnit.Kg);
        var tenKg = UnitConversion.ToStoredPounds(10m, WeightUnit.Kg);
        await InsertSessionAsync(user.Id, DaysAgo(2), user.Weighted, tenKg, EveryRep);

        var suggestion = (await GetTodayExerciseAsync(user.Client, user.Weighted)).Suggestion!;

        Assert.Equal(UnitConversion.ToStoredPounds(11m, WeightUnit.Kg), suggestion.SmallStepLb);
        Assert.Equal(UnitConversion.ToStoredPounds(12.5m, WeightUnit.Kg), suggestion.BiggerStepLb);
        Assert.Equal("11 kg", UnitConversion.FormatWeight(suggestion.SmallStepLb!.Value, WeightUnit.Kg));
        Assert.Equal("12.5 kg", UnitConversion.FormatWeight(suggestion.BiggerStepLb!.Value, WeightUnit.Kg));
        Assert.Equal(tenKg, suggestion.LastWeightLb);
    }

    [Fact]
    public async Task MissedRepsLastTime_NoSuggestion_SameWeightToday()
    {
        var user = await SignUpWithPlanAsync();
        await InsertSessionAsync(user.Id, DaysAgo(4), user.Weighted, 20m, EveryRep);
        await InsertSessionAsync(user.Id, DaysAgo(2), user.Weighted, 20m, MissedReps);

        var today = await GetTodayExerciseAsync(user.Client, user.Weighted);

        Assert.Null(today.Suggestion);
        Assert.True(today.MissedRepsLastTime);
        Assert.Equal(20m, today.WeightLb);
    }

    [Fact]
    public async Task NeverDoneBefore_NoSuggestionAndNoNote()
    {
        var user = await SignUpWithPlanAsync();

        var today = await GetTodayExerciseAsync(user.Client, user.Weighted);

        Assert.Null(today.Suggestion);
        Assert.False(today.MissedRepsLastTime);
        Assert.Null(today.WeightLb);
    }

    [Fact]
    public async Task AfterTheFirstSetToday_TheSuggestionIsGone_AndThePickedWeightIsTodaysWeight()
    {
        var user = await SignUpWithPlanAsync();
        await InsertSessionAsync(user.Id, DaysAgo(2), user.Weighted, 20m, EveryRep);
        var bigger = (await GetTodayExerciseAsync(user.Client, user.Weighted)).Suggestion!.BiggerStepLb!.Value;

        await LogSetAsync(user.Client, user.Weighted.Id, 12, bigger);

        var today = await GetTodayExerciseAsync(user.Client, user.Weighted);
        Assert.Null(today.Suggestion);
        Assert.False(today.MissedRepsLastTime);
        Assert.Equal(25m, Assert.Single(today.LoggedSets).WeightLb);
    }

    [Fact]
    public async Task Other_StoresTheExactPoundsOfAKgWeight()
    {
        var user = await SignUpWithPlanAsync();
        await PutUnitAsync(user.Client, WeightUnit.Kg);
        var thirteenKg = UnitConversion.ToStoredPounds(13m, WeightUnit.Kg);

        await LogSetAsync(user.Client, user.Weighted.Id, 12, thirteenKg);

        var logged = Assert.Single((await GetTodayExerciseAsync(user.Client, user.Weighted)).LoggedSets);
        Assert.Equal(thirteenKg, logged.WeightLb);
        Assert.Equal(13m, UnitConversion.ToDisplayWeight(logged.WeightLb!.Value, WeightUnit.Kg));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(2000.01)]
    public async Task Other_ZeroNegativeAndOverTheLimit_AreRejected(double weightLb)
    {
        var user = await SignUpWithPlanAsync();

        var response = await user.Client.PostAsJsonAsync(
            "/api/sets", new LogSetRequest(Guid.NewGuid(), user.Weighted.Id, 12, (decimal)weightLb), ApiJson.Options);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Other_TheHighestKgWeightIsAccepted()
    {
        var user = await SignUpWithPlanAsync();
        var max = UnitConversion.ToStoredPounds(WeightLimits.MaxShown(WeightUnit.Kg), WeightUnit.Kg);

        await LogSetAsync(user.Client, user.Weighted.Id, 12, max);

        Assert.Equal(max, Assert.Single((await GetTodayExerciseAsync(user.Client, user.Weighted)).LoggedSets).WeightLb);
    }

    [Fact]
    public async Task ThreeStaysInARow_BecomeTheQuieterLine()
    {
        var user = await SignUpWithPlanAsync();
        for (var daysAgo = 8; daysAgo >= 2; daysAgo -= 2)
        {
            await InsertSessionAsync(user.Id, DaysAgo(daysAgo), user.Weighted, 20m, EveryRep);
        }

        var suggestion = (await GetTodayExerciseAsync(user.Client, user.Weighted)).Suggestion!;

        Assert.Equal(3, suggestion.StaysInARow);
        Assert.True(suggestion.IsQuiet);
        Assert.Equal(22.5m, suggestion.SmallStepLb);
    }

    [Fact]
    public async Task SuggestionsUseOnlyTheUsersOwnSets()
    {
        var mine = await SignUpWithPlanAsync();
        var theirs = await SignUpWithPlanAsync();
        Assert.Equal(mine.Weighted.ExerciseId, theirs.Weighted.ExerciseId);

        // They hit every rep at 50 lb; I missed reps at 20 lb.
        await InsertSessionAsync(theirs.Id, DaysAgo(2), theirs.Weighted, 50m, EveryRep);
        await InsertSessionAsync(mine.Id, DaysAgo(2), mine.Weighted, 20m, MissedReps);

        var myToday = await GetTodayExerciseAsync(mine.Client, mine.Weighted);
        Assert.Null(myToday.Suggestion);
        Assert.True(myToday.MissedRepsLastTime);
        Assert.Equal(20m, myToday.WeightLb);

        var theirToday = await GetTodayExerciseAsync(theirs.Client, theirs.Weighted);
        Assert.Equal(50m, theirToday.Suggestion!.LastWeightLb);
        Assert.Equal(52.5m, theirToday.Suggestion.SmallStepLb);

        // A third user with no sets gets nothing from either of us.
        var newcomer = await SignUpWithPlanAsync();
        var newToday = await GetTodayExerciseAsync(newcomer.Client, newcomer.Weighted);
        Assert.Null(newToday.Suggestion);
        Assert.Null(newToday.LastTime);
        Assert.False(newToday.MissedRepsLastTime);
    }

    [Fact]
    public async Task Bodyweight_SuggestsMoreRepsPerSet()
    {
        var user = await SignUpWithPlanAsync(equipment: []);
        var exercise = user.Plan.Days.Single(d => d.DayOfWeek == factory.Today.DayOfWeek).Exercises[0];
        Assert.False(EquipmentNeeds.UsesWeight(exercise.Equipment));
        await InsertSessionAsync(user.Id, DaysAgo(2), exercise, null, EveryRep);

        var today = await GetTodayExerciseAsync(user.Client, exercise);

        Assert.Equal(new WeightSuggestionDto(null, 12, null, null, 13, 14, 0, false), today.Suggestion);
        Assert.Null(today.WeightLb);
    }

    // Helpers

    private sealed record SignedUpUser(HttpClient Client, Guid Id, PlanDto Plan, PlannedExerciseDto Weighted);

    private DateOnly DaysAgo(int days) => factory.Today.AddDays(-days);

    /// <summary>Signs up a user with a Muscle plan that trains today; <c>Weighted</c> is today's first exercise that lifts a weight.</summary>
    private async Task<SignedUpUser> SignUpWithPlanAsync(Equipment[]? equipment = null)
    {
        var client = factory.CreateBrowserClientWithLocalDate();
        var register = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest { Email = $"user-{Guid.NewGuid():N}@example.test", Password = "correct horse battery" });
        register.EnsureSuccessStatusCode();
        var me = await client.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me");

        var days = new[] { factory.Today.DayOfWeek, factory.Today.AddDays(2).DayOfWeek, factory.Today.AddDays(4).DayOfWeek };
        var response = await client.PostAsJsonAsync(
            "/api/plans", new PlanChoicesRequest(PlanFocus.Muscle, days, equipment ?? [Equipment.Dumbbell]), ApiJson.Options);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var plan = (await response.Content.ReadFromJsonAsync<PlanDto>(ApiJson.Options))!;

        var todays = plan.Days.Single(d => d.DayOfWeek == factory.Today.DayOfWeek).Exercises;
        var weighted = todays.FirstOrDefault(e => EquipmentNeeds.UsesWeight(e.Equipment)) ?? todays[0];
        return new SignedUpUser(client, me!.Id, plan, weighted);
    }

    private static async Task PutUnitAsync(HttpClient client, WeightUnit unit)
    {
        var response = await client.PutAsJsonAsync("/api/settings", new UserSettingsDto(unit, DistanceUnit.Miles));
        response.EnsureSuccessStatusCode();
    }

    private static async Task<TodayExerciseDto> GetTodayExerciseAsync(HttpClient client, PlannedExerciseDto exercise)
    {
        var today = await client.GetFromJsonAsync<TodayDto>("/api/today", ApiJson.Options);
        return today!.Exercises.Single(e => e.PlannedExerciseId == exercise.Id);
    }

    private static async Task LogSetAsync(HttpClient client, Guid plannedExerciseId, int reps, decimal? weightLb)
    {
        var response = await client.PostAsJsonAsync(
            "/api/sets", new LogSetRequest(Guid.NewGuid(), plannedExerciseId, reps, weightLb), ApiJson.Options);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    /// <summary>Inserts a past session with one set per entry in <paramref name="reps"/>, all at one weight.</summary>
    private async Task InsertSessionAsync(Guid userId, DateOnly date, PlannedExerciseDto exercise, decimal? weightLb, int[] reps)
    {
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var now = factory.Clock.GetUtcNow();
            var session = new WorkoutSession { Id = Guid.NewGuid(), UserId = userId, Date = date, StartedAt = now };
            db.WorkoutSessions.Add(session);
            for (var i = 0; i < reps.Length; i++)
            {
                db.SetLogs.Add(new SetLog
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    WorkoutSessionId = session.Id,
                    ExerciseId = exercise.ExerciseId,
                    PlannedExerciseId = exercise.Id,
                    SetNumber = i + 1,
                    Reps = reps[i],
                    WeightLb = weightLb,
                    CompletedAt = now,
                    UpdatedAt = now,
                });
            }

            await db.SaveChangesAsync();
        }
    }
}
