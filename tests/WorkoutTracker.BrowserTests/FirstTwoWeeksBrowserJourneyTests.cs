using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace WorkoutTracker.BrowserTests;

/// <summary>
/// The browser journey from #31: a shorter run of "a user's first two weeks"
/// in a real headless Chromium, against the app on a real port.
/// </summary>
/// <remarks>
/// The tests that run cover what is built today. The skipped one holds the
/// rest of the agreed run and is turned on, step by step, as #20 and #27 land.
/// </remarks>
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
    /// The rest of the agreed browser run. Each part is turned on by the PR
    /// that builds its feature, and the Skip goes when all four have landed.
    /// </summary>
    [Fact(Skip = "Needs #20/#27 (log sets, weight suggestions)")]
    public async Task CreatePlan_LogASetWithOneClick_StillLoggedAfterReload_AcceptASuggestion()
    {
        var page = await browser.NewPageAsync();
        await Task.CompletedTask;
        Assert.NotNull(page);

        // #18 (on, in CreatePlan_StartsToday_AndSurvivesReload): sign up and
        // create the plan on the plan page. Repeat those steps here first.

        // #19 (on, in CreatePlan_HomePageShowsTodaysWorkout): the home page
        // shows today's workout: 5 exercises at 4 × 8–12.

        // #20: enter a starting weight on the first exercise and log one set
        // with one click. It shows as logged ("1 of 20 sets done").

        // #20: reload the page (and log out and back in): the set is still logged.

        // #27: on a later day (the #18 fake clock), the exercise shows
        // "Ready to go up?". Accept the bigger step: today's weight is the new one.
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
