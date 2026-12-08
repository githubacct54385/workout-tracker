using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace WorkoutTracker.BrowserTests;

public class SwapBrowserTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    [Fact]
    public async Task SwapTodaysExercise_ShowsTheNewOne_AndSurvivesReload()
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

        await page.GetByLabel("Dumbbell", new() { Exact = true }).CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Create plan" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("Your new plan starts today");
        await page.GotoAsync("");

        var active = page.Locator(".exercise-card.active");
        var original = await active.Locator("h3").InnerTextAsync();
        await active.GetByRole(AriaRole.Button, new() { Name = "Swap exercise" }).ClickAsync();
        var why = active.GetByRole(AriaRole.Button, new() { Name = "I want something different" });
        await Expect(why.Or(active.Locator(".swap-options button").First)).ToBeVisibleAsync();
        if (await why.IsVisibleAsync())
        {
            await why.ClickAsync();
        }

        var option = active.Locator(".swap-options button").First;
        var picked = await option.Locator("span").First.InnerTextAsync();
        await option.ClickAsync();

        await Expect(active.Locator("h3")).ToHaveTextAsync(picked);
        await Expect(page.GetByText(original, new() { Exact = true })).ToHaveCountAsync(0);
        await page.ReloadAsync();
        await Expect(active.Locator("h3")).ToHaveTextAsync(picked);

        // Offline, the swap back is saved on the device and sent when the connection returns.
        await page.RouteAsync("**/api/**", route => route.AbortAsync());
        await active.GetByRole(AriaRole.Button, new() { Name = "Swap exercise" }).ClickAsync();
        await Expect(why.Or(active.Locator(".swap-options button").First)).ToBeVisibleAsync();
        if (await why.IsVisibleAsync())
        {
            await why.ClickAsync();
        }

        await active.Locator(".swap-options button").Filter(new() { HasText = "(your plan)" }).ClickAsync();
        await Expect(active.Locator("h3")).ToHaveTextAsync(original);
        await Expect(page.GetByText("Your swap is saved on this device")).ToBeVisibleAsync();

        await page.UnrouteAsync("**/api/**");
        await Expect(page.GetByText("Your swap is saved on this device")).ToHaveCountAsync(0, new() { Timeout = 20_000 });
        await page.ReloadAsync();
        await Expect(active.Locator("h3")).ToHaveTextAsync(original);
    }
}
