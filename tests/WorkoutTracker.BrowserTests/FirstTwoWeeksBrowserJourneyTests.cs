using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace WorkoutTracker.BrowserTests;

/// <summary>
/// The browser journey from #31: a shorter run of "a user's first two weeks"
/// in a real headless Chromium, against the app on a real port.
/// </summary>
/// <remarks>
/// The first test covers what is built today. The second holds the rest of
/// the agreed run and is turned on, step by step, as #18, #19, #20 and #27 land.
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
        await Expect(page.GetByText("Your daily workout will appear here.")).ToBeVisibleAsync();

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
    /// The rest of the agreed browser run. Each part is turned on by the PR
    /// that builds its feature, and the Skip goes when all four have landed.
    /// </summary>
    [Fact(Skip = "Needs #18/#19/#20/#27 (create a plan, today's workout, log sets, weight suggestions)")]
    public async Task CreatePlan_LogASetWithOneClick_StillLoggedAfterReload_AcceptASuggestion()
    {
        var page = await browser.NewPageAsync();
        await Task.CompletedTask;
        Assert.NotNull(page);

        // #18: sign up, open the plan page, pick Muscle, Mon/Wed/Fri and
        // dumbbells, and create the plan. The page shows the plan starting today.

        // #19: the home page shows today's workout: 5 exercises at 4 × 8–12.

        // #20: enter a starting weight on the first exercise and log one set
        // with one click. It shows as logged ("1 of 20 sets done").

        // #20: reload the page (and log out and back in): the set is still logged.

        // #27: on a later day (the #18 fake clock), the exercise shows
        // "Ready to go up?". Accept the bigger step: today's weight is the new one.
    }

    private static async Task ExpectKgAndKmAsync(IPage page)
    {
        await Expect(page.GetByLabel("Kilograms (kg)")).ToBeCheckedAsync();
        await Expect(page.GetByLabel("Kilometers (km)")).ToBeCheckedAsync();
    }
}
