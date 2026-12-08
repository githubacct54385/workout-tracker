using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using WorkoutTracker.Shared.Models;
using static Microsoft.Playwright.Assertions;

namespace WorkoutTracker.BrowserTests;

public class ExerciseDrawingBrowserTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    [Fact]
    public async Task PickingADrawnExercise_ShowsStartAndEnd_AndOtherExercisesShowNone()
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

        // Which exercises the rules pick isn't the point here, so put the bench press first
        // and an exercise with no drawing second. Every library exercise a plan can use for strength
        // has a drawing, so add one that doesn't.
        const string undrawn = "Exercise with no drawing";
        await browser.WithDatabaseAsync(async db =>
        {
            db.Exercises.Add(new Exercise
            {
                Id = Guid.NewGuid(),
                Name = undrawn,
                Kind = ExerciseKind.Strength,
                MuscleGroup = MuscleGroup.Core,
                Status = ExerciseStatus.Approved,
            });
            await db.SaveChangesAsync();
        });
        await PutAsync(email, "Dumbbell bench press", 0);
        await PutAsync(email, undrawn, 1);
        await page.GotoAsync("");

        var cards = page.Locator(".exercise-card");
        var drawings = page.Locator(".exercise-drawings");
        await cards.Nth(1).ClickAsync(new() { Position = new() { X = 30, Y = 20 } });
        await Expect(page.Locator(".muscle-map g.muscle.outlined").First).ToBeVisibleAsync();
        await Expect(drawings).ToHaveCountAsync(0);

        await cards.Nth(0).ClickAsync(new() { Position = new() { X = 30, Y = 20 } });
        await Expect(drawings.Locator("figcaption")).ToHaveTextAsync(["Start", "Press"]);
        await Expect(drawings.GetByRole(AriaRole.Img)).ToHaveCountAsync(2);

        // Drawings are matched by name, so a renamed or misspelled exercise would silently lose its own.
        (string Name, string End)[] others =
        [
            ("Goblet squat", "Squat"),
            ("Dumbbell Romanian deadlift", "Hinge"),
            ("Dumbbell bent-over row", "Pull"),
            ("Dumbbell floor press", "Press"),
            ("Dumbbell shoulder press", "Press"),
            ("Dumbbell lunge", "Lunge"),
            ("Dumbbell biceps curl", "Curl"),
            ("Overhead dumbbell triceps extension", "Lower"),
            ("Dumbbell hip thrust", "Thrust"),
            ("Push-up", "Lower"),
            ("Bodyweight squat", "Squat"),
            ("Glute bridge", "Bridge"),
            ("Dumbbell pullover", "Reach back"),
            ("Bodyweight single-leg Romanian deadlift", "Hinge"),
            ("Dumbbell calf raise", "Raise"),
            ("Barbell back squat", "Squat"),
            ("Barbell bench press", "Press"),
            ("Barbell hip thrust", "Thrust"),
            ("Decline push-up", "Lower"),
            ("Inverted row", "Pull"),
            ("Pike push-up", "Lower"),
            ("Plank to downward dog", "Push back"),
            ("Single-leg calf raise", "Raise"),
            ("Incline dumbbell press", "Press"),
            ("Barbell deadlift", "Stand"),
            ("Pull-up", "Pull"),
            ("Chin-up", "Pull"),
            ("Negative pull-up", "Lower"),
            ("Lat pulldown", "Pull"),
            ("Back extension", "Raise"),
            ("Superman hold", "Lift"),
            ("Band biceps curl", "Curl"),
            ("Towel biceps curl", "Curl"),
            ("Dumbbell wrist curl", "Curl"),
            ("Bench dip", "Lower"),
            ("Leg press", "Press"),
            ("Lying leg curl", "Curl"),
            ("Kettlebell swing", "Swing"),
            ("Dumbbell thruster", "Press"),
            ("Burpee", "Jump back"),
            ("Diamond push-up", "Lower"),
            ("Dumbbell lateral raise", "Raise"),
            ("Reverse snow angel", "Sweep"),
            ("Cable chest fly", "Squeeze"),
            ("Band pull-apart", "Pull apart"),
            ("Dumbbell sumo squat", "Squat"),
            ("Towel wring", "Twist"),
            ("Cable Pallof press", "Press"),
            ("Side-lying hip adduction", "Lift"),
            ("Prone Y-T-W raise", "W"),
            ("Prone lat pulldown", "Pull"),
        ];
        foreach (var (name, end) in others)
        {
            await PutAsync(email, name, 0);
            await page.GotoAsync("");
            await cards.Nth(0).ClickAsync(new() { Position = new() { X = 30, Y = 20 } });
            await Expect(drawings).ToContainTextAsync(name);
            await Expect(drawings.Locator("figcaption")).ToHaveTextAsync(["Start", end]);
        }

        // Holds and carries don't move from one position to another, so they get a single drawing.
        (string Name, string Label)[] holds = [("Plank", "Hold"), ("Dead hang", "Hold"), ("Farmer's carry", "Walk")];
        foreach (var (name, label) in holds)
        {
            await PutAsync(email, name, 0);
            await page.GotoAsync("");
            await cards.Nth(0).ClickAsync(new() { Position = new() { X = 30, Y = 20 } });
            await Expect(drawings).ToContainTextAsync(name);
            await Expect(drawings.Locator("figcaption")).ToHaveTextAsync([label]);
            await Expect(drawings.GetByRole(AriaRole.Img)).ToHaveCountAsync(1);
        }
    }

    [Fact]
    public async Task Settings_LinksToAPageWithEveryDrawing()
    {
        var page = await browser.NewPageAsync();
        await page.SetViewportSizeAsync(390, 844);
        await page.GotoAsync("register");
        await page.GetByLabel("Email").FillAsync($"browser-{Guid.NewGuid():N}@example.test");
        await page.GetByLabel("Password").FillAsync("correct horse battery");
        await page.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();
        await page.GetByRole(AriaRole.Link, new() { Name = "Settings" }).ClickAsync();
        await page.GetByRole(AriaRole.Link, new() { Name = "See all exercise drawings" }).ClickAsync();

        // One for every strength exercise in the library.
        await Expect(page.Locator(".exercise-drawings")).ToHaveCountAsync(55);
        await Expect(page.GetByRole(AriaRole.Group, new() { Name = "How to do Dumbbell pullover" })).ToBeVisibleAsync();
    }

    private Task PutAsync(string email, string exerciseName, int position) =>
        browser.WithDatabaseAsync(async db =>
        {
            var exercise = await db.Exercises.SingleAsync(e => e.Name == exerciseName);
            var user = await db.Users.SingleAsync(u => u.Email == email);
            var plan = await db.WorkoutPlans.Include(p => p.Days).ThenInclude(d => d.Exercises)
                .SingleAsync(p => p.UserId == user.Id);
            foreach (var planDay in plan.Days)
            {
                planDay.Exercises.OrderBy(e => e.Order).ElementAt(position).ExerciseId = exercise.Id;
            }

            await db.SaveChangesAsync();
        });
}
