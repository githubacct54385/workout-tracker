using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace WorkoutTracker.BrowserTests;

public class ResetPasswordBrowserTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    [Fact]
    public async Task OpenAResetLink_ChooseANewPassword_AndLogInWithIt()
    {
        var email = $"browser-{Guid.NewGuid():N}@example.test";
        var signUp = await browser.NewPageAsync();
        await signUp.GotoAsync("register");
        await signUp.GetByLabel("Email").FillAsync(email);
        await signUp.GetByLabel("Password").FillAsync("correct horse battery");
        await signUp.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();
        await Expect(signUp.GetByText("You don't have a plan yet.")).ToBeVisibleAsync();
        var token = await browser.CreateResetTokenAsync(email);

        // A separate browser, signed out, as from an email.
        var page = await browser.NewPageAsync();
        await page.GotoAsync($"reset-password#email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}");
        await page.GetByLabel("New password", new() { Exact = true }).FillAsync("staple lantern river");
        await page.GetByLabel("New password again").FillAsync("staple lantern river");
        await page.GetByRole(AriaRole.Button, new() { Name = "Save new password" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Status)).ToHaveTextAsync("Password changed.");

        await page.GetByRole(AriaRole.Link, new() { Name = "Log in" }).ClickAsync();
        await page.GetByLabel("Email").FillAsync(email);
        await page.GetByLabel("Password").FillAsync("staple lantern river");
        await page.GetByRole(AriaRole.Button, new() { Name = "Log in" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Navigation, new() { Name = "Main" })).ToBeVisibleAsync();
    }
}
