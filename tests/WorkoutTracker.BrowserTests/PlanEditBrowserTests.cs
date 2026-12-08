using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace WorkoutTracker.BrowserTests;

public class PlanEditBrowserTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    [Fact]
    public async Task EditThePlan_SwapFromNowOn_AndBeWarnedBeforeRegenerating()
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

        var weekday = DateTime.Now.DayOfWeek;
        var card = page.Locator(".plan-day").Filter(new() { HasText = $"{weekday} ·" });
        var names = card.Locator("li .exercise-name");
        await Expect(names.First).ToBeVisibleAsync();
        var count = await names.CountAsync();
        var first = await names.First.InnerTextAsync();

        await card.GetByRole(AriaRole.Button, new() { Name = $"Remove {first} from {weekday}" }).ClickAsync();
        await Expect(names).ToHaveCountAsync(count - 1);

        await card.GetByRole(AriaRole.Button, new() { Name = $"Add exercise to {weekday}" }).ClickAsync();
        await card.GetByRole(AriaRole.Combobox).SelectOptionAsync(new SelectOptionValue { Index = 1 });
        await Shot(page, card, "plan-add");
        await card.GetByRole(AriaRole.Button, new() { Name = "Add", Exact = true }).ClickAsync();
        await Expect(names).ToHaveCountAsync(count);
        await Shot(page, card, "plan-edited");

        await page.GetByRole(AriaRole.Button, new() { Name = "Regenerate plan" }).ClickAsync();
        var warning = page.GetByRole(AriaRole.Alertdialog);
        await Expect(warning).ToContainTextAsync("Your changes to this plan will be lost");
        await Shot(page, warning.GetByRole(AriaRole.Button, new() { Name = "Keep my plan" }), "regenerate-warning");
        await page.GetByRole(AriaRole.Button, new() { Name = "Keep my plan" }).ClickAsync();
        await Expect(names).ToHaveCountAsync(count);

        await page.GotoAsync("");
        var active = page.Locator(".exercise-card.active");
        await active.GetByRole(AriaRole.Button, new() { Name = "Swap exercise" }).ClickAsync();
        var why = active.GetByRole(AriaRole.Button, new() { Name = "I want something different" });
        await Expect(why.Or(active.Locator(".swap-options button").First)).ToBeVisibleAsync();
        if (await why.IsVisibleAsync())
        {
            await why.ClickAsync();
        }

        await active.GetByLabel("Use this from now on").CheckAsync();
        await Shot(page, active.Locator(".swap"), "swap-from-now-on");
        var option = active.Locator(".swap-options button").First;
        var picked = await option.Locator("span").First.InnerTextAsync();
        await option.ClickAsync();

        await Expect(active.Locator("h3")).ToHaveTextAsync(picked);
        await page.GotoAsync("plan");
        await Expect(names.First).ToHaveTextAsync(picked);
    }

    private static async Task Shot(IPage page, ILocator target, string name)
    {
        if (Environment.GetEnvironmentVariable("SHOTS") is { } folder)
        {
            await target.EvaluateAsync("e => e.scrollIntoView({ block: 'center' })");
            await page.ScreenshotAsync(new() { Path = Path.Combine(folder, name + ".png") });
        }
    }
}
