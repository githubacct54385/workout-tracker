using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace WorkoutTracker.BrowserTests;

public class LoadingScreenBrowserTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    private static readonly Regex AppFiles = new(@"/_framework/.+\.wasm$");
    private static readonly Regex SignInCheck = new(@"/api/auth/me$");

    [Fact]
    public async Task LoadingScreen_StaysUntilTheFirstScreen()
    {
        var page = await browser.NewPageAsync();
        var appFiles = new TaskCompletionSource();
        var signInCheck = new TaskCompletionSource();
        await HoldAsync(page, AppFiles, appFiles.Task);
        await HoldAsync(page, SignInCheck, signInCheck.Task);

        // The web fonts never answer; the loading screen must not wait for them.
        await HoldAsync(page, new Regex(@"fonts\.googleapis\.com/css"), new TaskCompletionSource().Task);

        await page.GotoAsync("", new() { WaitUntil = WaitUntilState.Commit });
        var loading = page.GetByText("Loading…");
        await Expect(loading).ToBeVisibleAsync();
        await Expect(page.Locator(".splash svg")).ToBeVisibleAsync();

        // The app has started and is waiting to hear who is signed in.
        var asked = page.WaitForRequestAsync(SignInCheck);
        appFiles.SetResult();
        await asked;
        await Expect(loading).ToBeVisibleAsync();

        signInCheck.SetResult();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Train with a plan" })).ToBeVisibleAsync();
        await Expect(loading).ToBeHiddenAsync();
    }

    [Fact]
    public async Task SlowLoad_SaysSo_AndOffersToTryAgain()
    {
        var page = await browser.NewPageAsync();
        await page.Clock.InstallAsync();
        await HoldAsync(page, AppFiles, new TaskCompletionSource().Task);
        await page.GotoAsync("", new() { WaitUntil = WaitUntilState.Commit });
        var tryAgain = page.GetByRole(AriaRole.Button, new() { Name = "Try again" });
        await Expect(page.GetByText("Loading…")).ToBeVisibleAsync();
        await Expect(tryAgain).ToBeHiddenAsync();

        await page.Clock.RunForAsync(15_000);

        await Expect(page.GetByText("This is taking longer than usual.")).ToBeVisibleAsync();
        await Expect(tryAgain).ToBeVisibleAsync();
    }

    [Fact]
    public async Task FailedLoad_SaysSo_AndTryingAgainOpensTheApp()
    {
        var page = await browser.NewPageAsync();
        await page.RouteAsync(AppFiles, route => route.AbortAsync());
        await page.GotoAsync("");
        await Expect(page.GetByRole(AriaRole.Alert).Filter(new() { HasText = "The app couldn’t load." })).ToBeVisibleAsync();

        await page.UnrouteAsync(AppFiles);
        await page.GetByRole(AriaRole.Button, new() { Name = "Try again" }).ClickAsync();

        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Train with a plan" })).ToBeVisibleAsync();
    }

    /// <summary>Keeps matching requests waiting until <paramref name="release"/> completes.</summary>
    private static async Task HoldAsync(IPage page, Regex url, Task release) =>
        await page.RouteAsync(url, async route =>
        {
            await release;
            await route.ContinueAsync();
        });
}
