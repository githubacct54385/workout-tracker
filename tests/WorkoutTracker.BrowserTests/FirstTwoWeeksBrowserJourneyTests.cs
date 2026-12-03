using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using WorkoutTracker.Shared.Models;
using static Microsoft.Playwright.Assertions;

namespace WorkoutTracker.BrowserTests;

/// <summary>
/// The browser journey from #31: a shorter run of "a user's first two weeks"
/// in a real headless Chromium, against the app on a real port.
/// </summary>
public class FirstTwoWeeksBrowserJourneyTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    private const string Password = "correct horse battery";

    [Fact]
    public async Task SignUp_ChooseKgAndKm_UnitsSurviveReloadAndLogInAgain()
    {
        var page = await browser.NewPageAsync();
        var email = $"browser-{Guid.NewGuid():N}@example.test";

        // Sign up through the page and land on the home page, signed in.
        await page.GotoAsync("register");
        await page.GetByLabel("Email").FillAsync(email);
        await page.GetByLabel("Password").FillAsync(Password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();
        await Expect(page.Locator("header")).ToContainTextAsync(email);
        await Expect(page.GetByText("You don't have a plan yet.")).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Link, new() { Name = "Create your plan" })).ToBeVisibleAsync();

        // Open Settings, switch to kg and km, and save.
        await page.GetByRole(AriaRole.Link, new() { Name = "Settings" }).ClickAsync();
        await page.GetByLabel("Kilograms (kg)").CheckAsync();
        await page.GetByLabel("Kilometers (km)").CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Status)).ToHaveTextAsync("Saved.");

        // Reload: still kg and km.
        await page.ReloadAsync();
        await ExpectKgAndKmAsync(page);

        // Log out, then log back in: still kg and km.
        await page.GetByRole(AriaRole.Button, new() { Name = "Log out" }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/login$"));
        await Expect(page.Locator("header")).Not.ToContainTextAsync(email);

        await page.GetByLabel("Email").FillAsync(email);
        await page.GetByLabel("Password").FillAsync(Password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Log in" }).ClickAsync();
        await Expect(page.Locator("header")).ToContainTextAsync(email);

        await page.GetByRole(AriaRole.Link, new() { Name = "Settings" }).ClickAsync();
        await ExpectKgAndKmAsync(page);
    }

    /// <summary>
    /// #18: sign up, open the plan page from the header, pick Muscle, Mon/Wed/Fri
    /// and dumbbells, and create the plan. The page shows it starting today, at
    /// 4 × 8–12, and it is still there after a reload. The browser sends its own
    /// local date and the app uses the real clock here, so "today" is the
    /// machine's date.
    /// </summary>
    [Fact]
    public async Task CreatePlan_StartsToday_AndSurvivesReload()
    {
        var page = await browser.NewPageAsync();
        var email = $"browser-{Guid.NewGuid():N}@example.test";

        await page.GotoAsync("register");
        await page.GetByLabel("Email").FillAsync(email);
        await page.GetByLabel("Password").FillAsync(Password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();
        await Expect(page.Locator("header")).ToContainTextAsync(email);

        await page.GetByRole(AriaRole.Link, new() { Name = "Plan", Exact = true }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Create your plan" })).ToBeVisibleAsync();
        await page.GetByLabel("Muscle: build size").CheckAsync();
        foreach (var day in new[] { "Monday", "Wednesday", "Friday" })
        {
            await page.GetByLabel(day, new() { Exact = true }).CheckAsync();
        }

        await page.GetByLabel("Dumbbell", new() { Exact = true }).CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Create plan" }).ClickAsync();

        await Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("Your new plan starts today");
        await ExpectPlanStartedTodayAsync(page);

        await page.ReloadAsync();
        await ExpectPlanStartedTodayAsync(page);
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Regenerate plan" })).ToBeVisibleAsync();
    }

    /// <summary>
    /// #19: sign up, create a Muscle plan with dumbbells whose training days
    /// include today (and two days later in the week), then open the home page
    /// from the header. It shows today's full-body workout: 5 exercise cards at
    /// 4 × 8–12 (bodyweight exercises with no weight shown at all, the others
    /// with "no weight yet"), and 0 of 20 sets done. The browser and the
    /// app use the machine's real date here.
    /// </summary>
    [Fact]
    public async Task CreatePlan_HomePageShowsTodaysWorkout()
    {
        var page = await browser.NewPageAsync();
        var email = $"browser-{Guid.NewGuid():N}@example.test";
        var today = DateTime.Now.Date;
        var trainingDays = new[] { today, today.AddDays(2), today.AddDays(4) }.Select(d => d.DayOfWeek).ToHashSet();

        await page.GotoAsync("register");
        await page.GetByLabel("Email").FillAsync(email);
        await page.GetByLabel("Password").FillAsync(Password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Link, new() { Name = "Create your plan" })).ToBeVisibleAsync();

        await page.GetByRole(AriaRole.Link, new() { Name = "Create your plan" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Create your plan" })).ToBeVisibleAsync();
        await page.GetByLabel("Muscle: build size").CheckAsync();
        foreach (var day in Enum.GetValues<DayOfWeek>())
        {
            await page.GetByLabel(day.ToString(), new() { Exact = true }).SetCheckedAsync(trainingDays.Contains(day));
        }

        await page.GetByLabel("Dumbbell", new() { Exact = true }).CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Create plan" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("Your new plan starts today");

        await page.GetByRole(AriaRole.Link, new() { Name = "Workout Tracker" }).ClickAsync();

        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToContainTextAsync("Full body day:");
        await Expect(page.Locator(".today-meta")).ToContainTextAsync("5 exercises · 20 sets · about 45 min");
        await Expect(page.Locator(".exercise-card")).ToHaveCountAsync(5);
        await Expect(page.Locator(".exercise-card .exercise-dose")).ToHaveTextAsync(Enumerable.Repeat("4 × 8–12", 5).ToArray());

        // Bodyweight exercises show sets and reps only; the others say "no weight yet".
        var cards = page.Locator(".exercise-card");
        for (var i = 0; i < 5; i++)
        {
            var card = cards.Nth(i);
            var target = card.Locator(".target");
            if (await card.Locator(".equipment").InnerTextAsync() == "Bodyweight")
            {
                await Expect(target).ToHaveTextAsync("4 × 8–12");
                await Expect(card).Not.ToContainTextAsync("no weight yet");
            }
            else
            {
                await Expect(target).ToHaveTextAsync("4 × 8–12 · no weight yet");
            }
        }

        await Expect(page.Locator(".sets-progress")).ToHaveTextAsync("0 of 20 sets done");
    }

    /// <summary>
    /// #20: sign up and create a Muscle plan with dumbbells that trains today.
    /// On the home page, type a starting weight on the first exercise that
    /// uses equipment and log a set with one click: it shows as logged, at
    /// 12 reps (the top of 8–12) and the typed weight, and the page counts
    /// "1 of 20 sets done". It is still logged after a reload and after logging
    /// out and back in. Then the set is edited to 10 reps, and deleted.
    /// </summary>
    [Fact]
    public async Task CreatePlan_LogASetWithOneClick_StillLoggedAfterReloadAndLogIn()
    {
        var page = await browser.NewPageAsync();
        var email = $"browser-{Guid.NewGuid():N}@example.test";
        await SignUpAndCreateMusclePlanTrainingTodayAsync(page, email);
        await page.GetByRole(AriaRole.Link, new() { Name = "Workout Tracker" }).ClickAsync();
        await Expect(page.Locator(".sets-progress")).ToHaveTextAsync("0 of 20 sets done");

        var card = page.Locator(".exercise-card").Filter(new() { Has = page.Locator(".no-weight") }).First;
        var logButton = card.GetByRole(AriaRole.Button, new() { Name = "Log set 1" });
        await Expect(card.GetByText("Enter a starting weight to log your first set.")).ToBeVisibleAsync();
        await Expect(logButton).ToBeDisabledAsync();
        await Expect(card.GetByLabel("Reps")).ToHaveValueAsync("12");

        await card.GetByLabel("Weight (lb)").FillAsync("20");
        await logButton.ClickAsync();

        await ExpectOneSetLoggedAsync(page, card, "12 reps @ 20 lb");
        await Expect(card.GetByRole(AriaRole.Button, new() { Name = "Log set 2" })).ToBeVisibleAsync();
        await Expect(card.GetByLabel("Weight (lb)")).ToHaveValueAsync("20");

        // Reload: still logged.
        await page.ReloadAsync();
        await ExpectOneSetLoggedAsync(page, card, "12 reps @ 20 lb");

        // Log out and back in: still logged.
        await page.GetByRole(AriaRole.Button, new() { Name = "Log out" }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/login$"));
        await page.GetByLabel("Email").FillAsync(email);
        await page.GetByLabel("Password").FillAsync(Password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Log in" }).ClickAsync();
        await Expect(page.Locator(".app-header")).ToContainTextAsync(email);
        await page.GetByRole(AriaRole.Link, new() { Name = "Workout Tracker" }).ClickAsync();
        await ExpectOneSetLoggedAsync(page, card, "12 reps @ 20 lb");

        // Edit the set to 10 reps.
        await card.GetByRole(AriaRole.Button, new() { Name = "Edit set 1" }).ClickAsync();
        await card.Locator(".logged-set").GetByLabel("Reps").FillAsync("10");
        await card.GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();
        await ExpectOneSetLoggedAsync(page, card, "10 reps @ 20 lb");

        // Delete it.
        await card.GetByRole(AriaRole.Button, new() { Name = "Delete set 1" }).ClickAsync();
        await Expect(page.Locator(".sets-progress")).ToHaveTextAsync("0 of 20 sets done");
        await Expect(card.Locator(".logged-set")).ToHaveCountAsync(0);
    }

    /// <summary>
    /// #27: sign up and create a Muscle plan with dumbbells that trains today.
    /// Two days ago the user did the first weighted exercise at 4 × 12 @ 20 lb,
    /// every rep (added straight to the database, since the pages only log
    /// today). Its card asks "Ready to go up?" with 22.5 lb, 25 lb, Stay and
    /// Other… (filled in with 20 lb, and 0 is refused). Taking the bigger step makes 25 lb today's weight: the next set
    /// is logged at 25 lb with one click, and the suggestion is gone.
    /// </summary>
    [Fact]
    public async Task OnALaterDay_AcceptAWeightSuggestion()
    {
        var page = await browser.NewPageAsync();
        var email = $"browser-{Guid.NewGuid():N}@example.test";
        await SignUpAndCreateMusclePlanTrainingTodayAsync(page, email);
        await page.GetByRole(AriaRole.Link, new() { Name = "Workout Tracker" }).ClickAsync();

        var card = page.Locator(".exercise-card").Filter(new() { Has = page.Locator(".no-weight") }).First;
        var exerciseId = Guid.Parse((await card.GetAttributeAsync("data-exercise-id"))!);
        await AddEarlierWorkoutAsync(email, exerciseId, DateOnly.FromDateTime(DateTime.Now.Date.AddDays(-2)), 20m);

        await page.ReloadAsync();
        card = page.Locator($".exercise-card[data-exercise-id='{exerciseId}']");
        var suggestion = card.GetByRole(AriaRole.Group, new() { Name = "Weight suggestion" });
        await Expect(suggestion).ToContainTextAsync("Ready to go up? Last time: 4 × 12 @ 20 lb, every rep done.");
        await Expect(suggestion.GetByRole(AriaRole.Button)).ToHaveTextAsync(["22.5 lb", "25 lb", "Stay at 20 lb", "Other…"]);
        await Expect(card.Locator(".target")).ToHaveTextAsync("4 × 8–12 @ 20 lb");

        // Other… is filled in with last time's weight and won't take 0.
        await suggestion.GetByRole(AriaRole.Button, new() { Name = "Other…" }).ClickAsync();
        await Expect(suggestion.GetByLabel("Today's weight (lb)")).ToHaveValueAsync("20");
        await suggestion.GetByLabel("Today's weight (lb)").FillAsync("0");
        await suggestion.GetByRole(AriaRole.Button, new() { Name = "Use this" }).ClickAsync();
        await Expect(suggestion.GetByRole(AriaRole.Alert)).ToHaveTextAsync("Enter a weight more than 0 and at most 2,000 lb.");
        await suggestion.GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();

        await suggestion.GetByRole(AriaRole.Button, new() { Name = "25 lb", Exact = true }).ClickAsync();

        await Expect(suggestion).ToHaveCountAsync(0);
        await Expect(card.Locator(".suggestion-chosen")).ToHaveTextAsync("Today: 25 lb");
        await Expect(card.GetByLabel("Weight (lb)")).ToHaveValueAsync("25");

        await card.GetByRole(AriaRole.Button, new() { Name = "Log set 1" }).ClickAsync();

        await ExpectOneSetLoggedAsync(page, card, "12 reps @ 25 lb");
        await Expect(card.GetByLabel("Weight (lb)")).ToHaveValueAsync("25");
        await Expect(card.Locator(".suggestion, .suggestion-chosen")).ToHaveCountAsync(0);

        // After a reload the choice is the logged weight, and nobody asks again.
        await page.ReloadAsync();
        await ExpectOneSetLoggedAsync(page, card, "12 reps @ 25 lb");
        await Expect(card.Locator(".suggestion")).ToHaveCountAsync(0);
    }

    /// <summary>
    /// Adds a finished workout on an earlier day for the user: 4 sets of 12
    /// reps of one exercise at one weight.
    /// </summary>
    private Task AddEarlierWorkoutAsync(string email, Guid exerciseId, DateOnly date, decimal weightLb) =>
        browser.WithDatabaseAsync(async db =>
        {
            var userId = await db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync();
            var now = DateTimeOffset.UtcNow;
            var session = new WorkoutSession { Id = Guid.NewGuid(), UserId = userId, Date = date, StartedAt = now };
            db.WorkoutSessions.Add(session);
            for (var set = 1; set <= 4; set++)
            {
                db.SetLogs.Add(new SetLog
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    WorkoutSessionId = session.Id,
                    ExerciseId = exerciseId,
                    SetNumber = set,
                    Reps = 12,
                    WeightLb = weightLb,
                    CompletedAt = now,
                    UpdatedAt = now,
                });
            }

            await db.SaveChangesAsync();
        });

    private static async Task SignUpAndCreateMusclePlanTrainingTodayAsync(IPage page, string email)
    {
        var today = DateTime.Now.Date;
        var trainingDays = new[] { today, today.AddDays(2), today.AddDays(4) }.Select(d => d.DayOfWeek).ToHashSet();

        await page.GotoAsync("register");
        await page.GetByLabel("Email").FillAsync(email);
        await page.GetByLabel("Password").FillAsync(Password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();
        await page.GetByRole(AriaRole.Link, new() { Name = "Create your plan" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Create your plan" })).ToBeVisibleAsync();
        await page.GetByLabel("Muscle: build size").CheckAsync();
        foreach (var day in Enum.GetValues<DayOfWeek>())
        {
            await page.GetByLabel(day.ToString(), new() { Exact = true }).SetCheckedAsync(trainingDays.Contains(day));
        }

        await page.GetByLabel("Dumbbell", new() { Exact = true }).CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Create plan" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("Your new plan starts today");
    }

    private static async Task ExpectOneSetLoggedAsync(IPage page, ILocator card, string set)
    {
        await Expect(page.Locator(".sets-progress")).ToHaveTextAsync("1 of 20 sets done");
        await Expect(card.Locator(".logged-set")).ToHaveCountAsync(1);
        await Expect(card.Locator(".logged-set .set-value")).ToHaveTextAsync(set);
        await Expect(card.Locator(".sets-done")).ToHaveTextAsync("(1 of 4 sets done)");
    }

    private static async Task ExpectPlanStartedTodayAsync(IPage page)
    {
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Current plan" })).ToBeVisibleAsync();
        await Expect(page.GetByText("Muscle focus, 3 days a week. Started today")).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Monday · Full body" })).ToBeVisibleAsync();
        await Expect(page.Locator(".exercise-dose").First).ToHaveTextAsync("4 × 8–12");
    }

    private static async Task ExpectKgAndKmAsync(IPage page)
    {
        await Expect(page.GetByLabel("Kilograms (kg)")).ToBeCheckedAsync();
        await Expect(page.GetByLabel("Kilometers (km)")).ToBeCheckedAsync();
    }
}
