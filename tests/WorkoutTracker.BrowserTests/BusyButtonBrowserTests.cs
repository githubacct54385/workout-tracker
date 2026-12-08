using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace WorkoutTracker.BrowserTests;

public class BusyButtonBrowserTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    [Fact]
    public async Task LoggingASlowSet_ShowsASpinner_AndTheButtonCannotBeTappedAgain()
    {
        var page = await browser.NewPageAsync();
        await page.SetViewportSizeAsync(390, 844);
        await page.GotoAsync("register");
        await page.GetByLabel("Email").FillAsync($"browser-{Guid.NewGuid():N}@example.test");
        await page.GetByLabel("Password").FillAsync("correct horse battery");
        await page.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();
        await page.GetByRole(AriaRole.Link, new() { Name = "Create your plan" }).ClickAsync();
        await page.GetByLabel("Muscle: build size").CheckAsync();
        foreach (var day in Enum.GetValues<DayOfWeek>())
        {
            var training = day == DateTime.Now.DayOfWeek || day == DateTime.Now.AddDays(3).DayOfWeek;
            await page.GetByLabel(day.ToString(), new() { Exact = true }).SetCheckedAsync(training);
        }

        await page.GetByRole(AriaRole.Button, new() { Name = "Create plan" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("Your new plan starts today");
        await page.GotoAsync("");

        // Hold the request back, as a cold server would.
        var release = new TaskCompletionSource();
        var requests = 0;
        await page.RouteAsync("**/api/sets**", async route =>
        {
            Interlocked.Increment(ref requests);
            await release.Task;
            await route.ContinueAsync();
        });

        var log = page.Locator("button.log-set").First;
        await log.ClickAsync();

        await Expect(log).ToBeDisabledAsync();
        await Expect(log).ToHaveAttributeAsync("aria-busy", "true");
        await Expect(log.Locator(".spinner")).ToHaveCSSAsync("opacity", "1");
        await Expect(page.GetByText("Working…")).ToHaveCountAsync(1);
        await log.ClickAsync(new() { Force = true });

        release.SetResult();
        await Expect(page.Locator(".logged-set")).ToHaveCountAsync(1);
        await Expect(page.Locator(".spinner")).ToHaveCountAsync(0);
        await Expect(page.GetByText("Working…")).ToHaveCountAsync(0);
        Assert.Equal(1, requests);
    }
}
