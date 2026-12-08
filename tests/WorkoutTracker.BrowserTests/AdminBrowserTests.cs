using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace WorkoutTracker.BrowserTests;

public class AdminBrowserTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    [Fact]
    public async Task Admin_SignsInWithACode_AndTheLinkLetsAUserSetANewPassword()
    {
        var friend = $"browser-{Guid.NewGuid():N}@example.test";
        var friendPage = await browser.NewPageAsync();
        await friendPage.GotoAsync("register");
        await friendPage.GetByLabel("Email").FillAsync(friend);
        await friendPage.GetByLabel("Password").FillAsync("correct horse battery");
        await friendPage.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();
        await Expect(friendPage.GetByRole(AriaRole.Link, new() { Name = "Create your plan" })).ToBeVisibleAsync();

        // Someone who isn't an admin finds nothing there.
        await friendPage.GotoAsync("admin");
        await Expect(friendPage.GetByRole(AriaRole.Heading, new() { Name = "Not found" })).ToBeVisibleAsync();

        var admin = $"admin-{Guid.NewGuid():N}@example.test";
        var recoveryCode = await browser.CreateAdminAsync(admin, "admin lantern river");
        var page = await browser.NewPageAsync();
        await page.SetViewportSizeAsync(390, 844);
        await page.GotoAsync("login");
        await page.GetByLabel("Email").FillAsync(admin);
        await page.GetByLabel("Password").FillAsync("admin lantern river");
        await page.GetByRole(AriaRole.Button, new() { Name = "Log in" }).ClickAsync();
        await page.GetByLabel("Code").FillAsync(recoveryCode);
        await page.GetByRole(AriaRole.Button, new() { Name = "Continue" }).ClickAsync();

        await page.GetByRole(AriaRole.Region, new() { Name = friend }).GetByRole(AriaRole.Button).ClickAsync();
        var linkBox = page.GetByLabel("Reset link", new() { Exact = true });
        await Expect(linkBox).ToHaveValueAsync(new Regex("/reset-password#email="));
        var link = await linkBox.InputValueAsync();

        var resetPage = await browser.NewPageAsync();
        await resetPage.GotoAsync(link);
        await resetPage.GetByLabel("New password", new() { Exact = true }).FillAsync("staple lantern river");
        await resetPage.GetByLabel("New password again").FillAsync("staple lantern river");
        await resetPage.GetByRole(AriaRole.Button, new() { Name = "Save new password" }).ClickAsync();
        await Expect(resetPage.GetByRole(AriaRole.Status)).ToContainTextAsync("Password changed");
    }

    [Fact]
    public async Task Admin_CreatesAnInviteCode_AndSeesItInTheList()
    {
        var admin = $"admin-{Guid.NewGuid():N}@example.test";
        var recoveryCode = await browser.CreateAdminAsync(admin, "admin lantern river");
        var page = await browser.NewPageAsync();
        await page.SetViewportSizeAsync(390, 844);
        await page.GotoAsync("login");
        await page.GetByLabel("Email").FillAsync(admin);
        await page.GetByLabel("Password").FillAsync("admin lantern river");
        await page.GetByRole(AriaRole.Button, new() { Name = "Log in" }).ClickAsync();
        await page.GetByLabel("Code").FillAsync(recoveryCode);
        await page.GetByRole(AriaRole.Button, new() { Name = "Continue" }).ClickAsync();

        await page.GetByLabel("Who it's for (optional)").FillAsync("Sam");
        await page.GetByRole(AriaRole.Button, new() { Name = "Create invite code" }).ClickAsync();

        await Expect(page.GetByLabel("New invite code")).ToHaveValueAsync(new Regex("^[2-9A-Z]{4}-[2-9A-Z]{4}-[2-9A-Z]{4}$"));
        var invite = page.GetByRole(AriaRole.Region, new() { Name = "Invite for Sam" });
        await Expect(invite).ToContainTextAsync("Unused");
        await invite.GetByRole(AriaRole.Button, new() { Name = "Delete" }).ClickAsync();
        await Expect(invite).ToHaveCountAsync(0);
    }
}
