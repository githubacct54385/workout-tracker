using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace WorkoutTracker.BrowserTests;

public class SubmissionBrowserTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    [Fact]
    public async Task ASuggestedExercise_IsApprovedByTheAdmin()
    {
        var page = await browser.NewPageAsync();
        await page.SetViewportSizeAsync(390, 844);
        await page.GotoAsync("register");
        await page.GetByLabel("Email").FillAsync($"browser-{Guid.NewGuid():N}@example.test");
        await page.GetByLabel("Password").FillAsync("correct horse battery");
        await page.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();
        await page.GetByRole(AriaRole.Link, new() { Name = "Settings" }).ClickAsync();
        await page.GetByRole(AriaRole.Link, new() { Name = "Suggest an exercise" }).ClickAsync();

        await page.GetByLabel("Name").FillAsync("Hammer curl");
        await page.GetByLabel("How to do it").FillAsync("Curl with palms facing each other.");
        await page.GetByLabel("Main muscle").SelectOptionAsync("Biceps");
        await page.GetByLabel("Dumbbell", new() { Exact = true }).CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Send for review" }).ClickAsync();
        var mine = page.GetByRole(AriaRole.Region, new() { Name = "Hammer curl" });
        await Expect(mine).ToContainTextAsync("Waiting for review");

        var admin = $"admin-{Guid.NewGuid():N}@example.test";
        var recoveryCode = await browser.CreateAdminAsync(admin, "admin lantern river");
        var adminPage = await browser.NewPageAsync();
        await adminPage.GotoAsync("login");
        await adminPage.GetByLabel("Email").FillAsync(admin);
        await adminPage.GetByLabel("Password").FillAsync("admin lantern river");
        await adminPage.GetByRole(AriaRole.Button, new() { Name = "Log in" }).ClickAsync();
        await adminPage.GetByLabel("Code").FillAsync(recoveryCode);
        await adminPage.GetByRole(AriaRole.Button, new() { Name = "Continue" }).ClickAsync();

        var review = adminPage.GetByRole(AriaRole.Region, new() { Name = "Review Hammer curl" });
        await review.GetByLabel("Note to them (optional)").FillAsync("Nice one.");
        await review.GetByRole(AriaRole.Button, new() { Name = "Approve" }).ClickAsync();
        await Expect(review).ToHaveCountAsync(0);

        await page.ReloadAsync();
        await Expect(mine).ToContainTextAsync("Approved");
        await Expect(mine).ToContainTextAsync("Nice one.");
    }
}
