using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace WorkoutTracker.BrowserTests;

public class DeleteAccountBrowserTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    [Fact]
    public async Task Deleting_AsksFirst_ThenSignsOut()
    {
        var page = await browser.NewPageAsync();
        await page.SetViewportSizeAsync(390, 844);
        var email = $"browser-{Guid.NewGuid():N}@example.test";
        await page.GotoAsync("register");
        await page.GetByRole(AriaRole.Link, new() { Name = "What we store about you" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Privacy" })).ToBeVisibleAsync();
        await page.GotoAsync("register");
        await page.GetByLabel("Email").FillAsync(email);
        await page.GetByLabel("Password").FillAsync("correct horse battery");
        await page.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();
        await page.GetByRole(AriaRole.Link, new() { Name = "Settings" }).ClickAsync();

        var download = await page.RunAndWaitForDownloadAsync(
            () => page.GetByRole(AriaRole.Link, new() { Name = "Download my data" }).ClickAsync());
        Assert.Equal("workout-data.json", download.SuggestedFilename);
        Assert.Contains(email, await File.ReadAllTextAsync(await download.PathAsync()), StringComparison.Ordinal);

        await page.GetByRole(AriaRole.Button, new() { Name = "Delete my account" }).ClickAsync();
        var confirm = page.GetByRole(AriaRole.Button, new() { Name = "Delete account", Exact = true });
        await Expect(confirm).ToBeDisabledAsync();
        await page.GetByLabel("Your password").FillAsync("correct horse battery");
        await page.GetByLabel("I understand this can't be undone").CheckAsync();
        await confirm.ClickAsync();

        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Log in" })).ToBeVisibleAsync();
        await page.GetByLabel("Email").FillAsync(email);
        await page.GetByLabel("Password").FillAsync("correct horse battery");
        await page.GetByRole(AriaRole.Button, new() { Name = "Log in" }).ClickAsync();
        await Expect(page.GetByText("Invalid email or password.")).ToBeVisibleAsync();
    }
}
