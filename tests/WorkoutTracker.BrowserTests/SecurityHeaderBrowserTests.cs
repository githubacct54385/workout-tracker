using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace WorkoutTracker.BrowserTests;

public class SecurityHeaderBrowserTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    [Fact]
    public async Task TheApp_RunsWithoutBreakingItsOwnSecurityPolicy()
    {
        var page = await browser.NewPageAsync();
        var blocked = new List<string>();
        page.Console += (_, message) =>
        {
            if (message.Text.Contains("Content Security Policy", StringComparison.Ordinal))
            {
                blocked.Add(message.Text);
            }
        };

        await page.GotoAsync("register");
        await page.GetByLabel("Email").FillAsync($"browser-{Guid.NewGuid():N}@example.test");
        await page.GetByLabel("Password").FillAsync("correct horse battery");
        await page.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();
        await page.GetByRole(AriaRole.Link, new() { Name = "Settings" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Settings" })).ToBeVisibleAsync();

        Assert.Empty(blocked);
    }
}
