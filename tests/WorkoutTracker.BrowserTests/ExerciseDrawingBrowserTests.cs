using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace WorkoutTracker.BrowserTests;

public class ExerciseDrawingBrowserTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    [Fact]
    public async Task PickingDumbbellBenchPress_ShowsStartAndPress_AndOtherExercisesShowNone()
    {
        var page = await browser.NewPageAsync();
        await page.SetViewportSizeAsync(390, 844);
        var email = $"browser-{Guid.NewGuid():N}@example.test";
        await page.GotoAsync("register");
        await page.GetByLabel("Email").FillAsync(email);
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

        // Which exercises the rules pick isn't the point here, so put the bench press first.
        await browser.WithDatabaseAsync(async db =>
        {
            var bench = await db.Exercises.SingleAsync(e => e.Name == "Dumbbell bench press");
            var user = await db.Users.SingleAsync(u => u.Email == email);
            var plan = await db.WorkoutPlans.Include(p => p.Days).ThenInclude(d => d.Exercises)
                .SingleAsync(p => p.UserId == user.Id);
            foreach (var planDay in plan.Days)
            {
                planDay.Exercises.OrderBy(e => e.Order).First().ExerciseId = bench.Id;
            }

            await db.SaveChangesAsync();
        });
        await page.GotoAsync("");

        var cards = page.Locator(".exercise-card");
        var drawings = page.Locator(".exercise-drawings");
        await cards.Nth(1).ClickAsync(new() { Position = new() { X = 30, Y = 20 } });
        await Expect(page.Locator(".muscle-map g.muscle.outlined").First).ToBeVisibleAsync();
        await Expect(drawings).ToHaveCountAsync(0);

        await cards.Nth(0).ClickAsync(new() { Position = new() { X = 30, Y = 20 } });
        await Expect(drawings.Locator("figcaption")).ToHaveTextAsync(["Start", "Press"]);
        await Expect(drawings.GetByRole(AriaRole.Img)).ToHaveCountAsync(2);
    }
}
