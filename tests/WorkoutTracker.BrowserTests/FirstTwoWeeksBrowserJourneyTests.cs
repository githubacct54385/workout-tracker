using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using WorkoutTracker.Shared.Models;
using static Microsoft.Playwright.Assertions;

namespace WorkoutTracker.BrowserTests;

/// <summary>
/// The browser journey from #31: a shorter run of "a user's first two weeks"
/// in a real headless Chromium, against the app on a real port.
/// </summary>
public class FirstTwoWeeksBrowserJourneyTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    private const string Password = "correct horse battery";

    [Fact]
    public async Task SignUp_ChooseKgAndKm_UnitsSurviveReloadAndLogInAgain()
    {
        var page = await browser.NewPageAsync();
        var email = $"browser-{Guid.NewGuid():N}@example.test";

        // Sign up through the page and land on the home page, signed in.
        await page.GotoAsync("register");
        await page.GetByLabel("Email").FillAsync(email);
        await page.GetByLabel("Password").FillAsync(Password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();
        await Expect(page.GetByText("You don't have a plan yet.")).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Link, new() { Name = "Create your plan" })).ToBeVisibleAsync();

        // Open Settings from the tab bar: it says who is signed in. Switch to kg and km, and save.
        await page.GetByRole(AriaRole.Link, new() { Name = "Settings" }).ClickAsync();
        await Expect(page.Locator(".account-email")).ToHaveTextAsync(email);
        await page.GetByLabel("Kilograms (kg)").CheckAsync();
        await page.GetByLabel("Kilometers (km)").CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Status)).ToHaveTextAsync("Saved.");

        // Reload: still kg and km.
        await page.ReloadAsync();
        await ExpectKgAndKmAsync(page);

        // Log out, then log back in: still kg and km.
        await page.GetByRole(AriaRole.Button, new() { Name = "Log out" }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/login$"));
        await Expect(TabBar(page)).ToHaveCountAsync(0);

        await page.GetByLabel("Email").FillAsync(email);
        await page.GetByLabel("Password").FillAsync(Password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Log in" }).ClickAsync();
        await Expect(TabBar(page)).ToBeVisibleAsync();

        await page.GetByRole(AriaRole.Link, new() { Name = "Settings" }).ClickAsync();
        await Expect(page.Locator(".account-email")).ToHaveTextAsync(email);
        await ExpectKgAndKmAsync(page);

        // Change the password: mismatched entries are caught, then it saves.
        await page.GetByRole(AriaRole.Button, new() { Name = "Change password" }).ClickAsync();
        await page.GetByLabel("Current password").FillAsync(Password);
        await page.GetByLabel("New password", new() { Exact = true }).FillAsync("staple lantern river");
        await page.GetByLabel("New password again").FillAsync("staple lantern rivet");
        await page.GetByRole(AriaRole.Button, new() { Name = "Save new password" }).ClickAsync();
        await Expect(page.GetByText("The new passwords don't match.")).ToBeVisibleAsync();

        await page.GetByLabel("New password again").FillAsync("staple lantern river");
        await page.GetByRole(AriaRole.Button, new() { Name = "Save new password" }).ClickAsync();
        await Expect(page.GetByText("Password changed.")).ToBeVisibleAsync();
    }

    /// <summary>
    /// #18: sign up, open the plan page from the tab bar, pick Muscle, Mon/Wed/Fri
    /// and dumbbells, and create the plan. The page shows it starting today, at
    /// 4 × 8–12, and it is still there after a reload. The browser sends its own
    /// local date and the app uses the real clock here, so "today" is the
    /// machine's date.
    /// </summary>
    [Fact]
    public async Task CreatePlan_StartsToday_AndSurvivesReload()
    {
        var page = await browser.NewPageAsync();
        var email = $"browser-{Guid.NewGuid():N}@example.test";

        await page.GotoAsync("register");
        await page.GetByLabel("Email").FillAsync(email);
        await page.GetByLabel("Password").FillAsync(Password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();
        await Expect(TabBar(page)).ToBeVisibleAsync();

        await page.GetByRole(AriaRole.Link, new() { Name = "Plan", Exact = true }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Link, new() { Name = "Plan", Exact = true })).ToHaveAttributeAsync("aria-current", "page");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Create your plan" })).ToBeVisibleAsync();
        await page.GetByLabel("Muscle: build size").CheckAsync();
        foreach (var day in new[] { "Monday", "Wednesday", "Friday" })
        {
            await page.GetByLabel(day, new() { Exact = true }).CheckAsync();
        }

        await page.GetByLabel("Dumbbell", new() { Exact = true }).CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Create plan" }).ClickAsync();

        await Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("Your new plan starts today");
        await ExpectPlanStartedTodayAsync(page);

        await page.ReloadAsync();
        await ExpectPlanStartedTodayAsync(page);
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Regenerate plan" })).ToBeVisibleAsync();
    }

    /// <summary>
    /// #19: sign up, create a Muscle plan with dumbbells whose training days
    /// include today (and two days later in the week), then open Today from the
    /// tab bar. It shows today's full-body workout: 5 exercise cards at
    /// 4 × 8–12 (bodyweight exercises with no weight shown at all, the others
    /// with "no weight yet"), and 0 of 20 sets done. The browser and the
    /// app use the machine's real date here.
    /// </summary>
    [Fact]
    public async Task CreatePlan_HomePageShowsTodaysWorkout()
    {
        var page = await browser.NewPageAsync();
        var email = $"browser-{Guid.NewGuid():N}@example.test";
        var today = DateTime.Now.Date;
        var trainingDays = new[] { today, today.AddDays(2), today.AddDays(4) }.Select(d => d.DayOfWeek).ToHashSet();

        await page.GotoAsync("register");
        await page.GetByLabel("Email").FillAsync(email);
        await page.GetByLabel("Password").FillAsync(Password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Link, new() { Name = "Create your plan" })).ToBeVisibleAsync();

        await page.GetByRole(AriaRole.Link, new() { Name = "Create your plan" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Create your plan" })).ToBeVisibleAsync();
        await page.GetByLabel("Muscle: build size").CheckAsync();
        foreach (var day in Enum.GetValues<DayOfWeek>())
        {
            await page.GetByLabel(day.ToString(), new() { Exact = true }).SetCheckedAsync(trainingDays.Contains(day));
        }

        await page.GetByLabel("Dumbbell", new() { Exact = true }).CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Create plan" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("Your new plan starts today");

        await page.GetByRole(AriaRole.Link, new() { Name = "Today" }).ClickAsync();

        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync("Full body");
        await Expect(page.Locator(".today-meta")).ToContainTextAsync("5 exercises · 20 sets · about 45 min");
        await Expect(page.Locator(".exercise-card")).ToHaveCountAsync(5);
        await Expect(page.Locator(".exercise-card .exercise-dose")).ToHaveTextAsync(Enumerable.Repeat("4 × 8–12", 5).ToArray());

        // Bodyweight exercises show sets and reps only; the others say "no weight yet".
        var cards = page.Locator(".exercise-card");
        for (var i = 0; i < 5; i++)
        {
            var card = cards.Nth(i);
            var target = card.Locator(".target");
            if (await card.Locator(".equipment").InnerTextAsync() == "Bodyweight")
            {
                await Expect(target).ToHaveTextAsync("4 × 8–12");
                await Expect(card).Not.ToContainTextAsync("no weight yet");
            }
            else
            {
                await Expect(target).ToHaveTextAsync("4 × 8–12 · no weight yet");
            }
        }

        await Expect(page.Locator(".sets-progress")).ToHaveTextAsync("0 of 20 sets done · 0 of 5 exercises");
    }

    /// <summary>
    /// #20: sign up and create a Muscle plan with dumbbells that trains today.
    /// On Today, open the first exercise that uses equipment, type a starting
    /// weight and log a set with one click: it shows as logged, at 12 reps (the
    /// top of 8–12) and the typed weight, and the page counts "1 of 20 sets
    /// done". It is still logged after a reload and after logging out and back
    /// in. Switching to kg and back converts what is shown without drift. Then
    /// the set is edited to 10 reps, and deleted.
    /// </summary>
    [Fact]
    public async Task CreatePlan_LogASetWithOneClick_StillLoggedAfterReloadAndLogIn()
    {
        var page = await browser.NewPageAsync();
        var email = $"browser-{Guid.NewGuid():N}@example.test";
        await SignUpAndCreateMusclePlanTrainingTodayAsync(page, email);
        await page.GetByRole(AriaRole.Link, new() { Name = "Today" }).ClickAsync();
        await Expect(page.Locator(".sets-progress")).ToContainTextAsync("0 of 20 sets done");

        var card = page.Locator($".exercise-card[data-exercise-id='{await FirstWeightedExerciseIdAsync(page)}']");
        await OpenAsync(card);
        var logButton = card.GetByRole(AriaRole.Button, new() { Name = "Log set 1" });
        await Expect(card.GetByText("First time. Pick a weight you could lift 12 times with good form.")).ToBeVisibleAsync();
        await Expect(logButton).ToBeDisabledAsync();
        await Expect(card.GetByLabel("Reps")).ToHaveValueAsync("12");

        await card.GetByLabel("Weight (lb)").FillAsync("20");
        await logButton.ClickAsync();

        await ExpectOneSetLoggedAsync(page, card, "12 × 20 lb");
        await Expect(card.GetByRole(AriaRole.Button, new() { Name = "Log set 2" })).ToBeVisibleAsync();
        await Expect(card.GetByLabel("Weight (lb)")).ToHaveValueAsync("20");

        // Reload: still logged, and it is the exercise you're on.
        await page.ReloadAsync();
        await ExpectOneSetLoggedAsync(page, card, "12 × 20 lb");

        // Log out (from Settings) and back in: still logged.
        await page.GetByRole(AriaRole.Link, new() { Name = "Settings" }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Log out" }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/login$"));
        await page.GetByLabel("Email").FillAsync(email);
        await page.GetByLabel("Password").FillAsync(Password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Log in" }).ClickAsync();
        await Expect(TabBar(page)).ToBeVisibleAsync();
        await page.GetByRole(AriaRole.Link, new() { Name = "Today" }).ClickAsync();
        await ExpectOneSetLoggedAsync(page, card, "12 × 20 lb");

        // #31: switch to kg, and the logged set shows in kg; switch back, and it is exactly 20 lb again.
        await SwitchWeightUnitAsync(page, "Kilograms (kg)");
        await ExpectOneSetLoggedAsync(page, card, "12 × 9.1 kg");
        await Expect(card.GetByLabel("Weight (kg)")).ToHaveValueAsync("9.1");
        await SwitchWeightUnitAsync(page, "Pounds (lb)");
        await ExpectOneSetLoggedAsync(page, card, "12 × 20 lb");
        await Expect(card.GetByLabel("Weight (lb)")).ToHaveValueAsync("20");

        // Tap the set to edit it to 10 reps.
        await card.GetByRole(AriaRole.Button, new() { Name = "Edit set 1" }).ClickAsync();
        await card.Locator(".logged-set").GetByLabel("Reps").FillAsync("10");
        await card.GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();
        await ExpectOneSetLoggedAsync(page, card, "10 × 20 lb");

        // Tap it again and delete it.
        await card.GetByRole(AriaRole.Button, new() { Name = "Edit set 1" }).ClickAsync();
        await card.GetByRole(AriaRole.Button, new() { Name = "Delete set 1" }).ClickAsync();
        await Expect(page.Locator(".sets-progress")).ToContainTextAsync("0 of 20 sets done");
        await Expect(card.Locator(".logged-set")).ToHaveCountAsync(0);
    }

    /// <summary>
    /// #27: sign up and create a Muscle plan with dumbbells that trains today.
    /// Two days ago the user did the first weighted exercise at 4 × 12 @ 20 lb,
    /// every rep (added straight to the database, since the pages only log
    /// today). Its card asks "Ready to go up?" with 22.5 lb, 25 lb, Stay and
    /// Other… (filled in with 20 lb, and 0 is refused). Taking the bigger step makes 25 lb today's weight: the next set
    /// is logged at 25 lb with one click, and the suggestion is gone.
    /// </summary>
    [Fact]
    public async Task OnALaterDay_AcceptAWeightSuggestion()
    {
        var page = await browser.NewPageAsync();
        var email = $"browser-{Guid.NewGuid():N}@example.test";
        await SignUpAndCreateMusclePlanTrainingTodayAsync(page, email);
        await page.GetByRole(AriaRole.Link, new() { Name = "Today" }).ClickAsync();

        var exerciseId = await FirstWeightedExerciseIdAsync(page);
        await AddEarlierWorkoutAsync(email, exerciseId, DateOnly.FromDateTime(DateTime.Now.Date.AddDays(-2)), 20m);

        await page.ReloadAsync();
        var card = page.Locator($".exercise-card[data-exercise-id='{exerciseId}']");
        await Expect(card.Locator(".target")).ToHaveTextAsync("4 × 8–12 @ 20 lb");
        await OpenAsync(card);
        var suggestion = card.GetByRole(AriaRole.Group, new() { Name = "Weight suggestion" });
        await Expect(suggestion).ToContainTextAsync("Ready to go up? Last time: 4 × 12 @ 20 lb, every rep done.");
        await Expect(suggestion.GetByRole(AriaRole.Button)).ToHaveTextAsync(["22.5 lb", "25 lb", "Stay at 20 lb", "Other…"]);
        await Expect(card.Locator(".target")).ToHaveTextAsync("4 × 8–12 @ 20 lb");

        // Other… is filled in with last time's weight and won't take 0.
        await suggestion.GetByRole(AriaRole.Button, new() { Name = "Other…" }).ClickAsync();
        await Expect(suggestion.GetByLabel("Today's weight (lb)")).ToHaveValueAsync("20");
        await suggestion.GetByLabel("Today's weight (lb)").FillAsync("0");
        await suggestion.GetByRole(AriaRole.Button, new() { Name = "Use this" }).ClickAsync();
        await Expect(suggestion.GetByRole(AriaRole.Alert)).ToHaveTextAsync("Enter a weight more than 0 and at most 2,000 lb.");
        await suggestion.GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();

        await suggestion.GetByRole(AriaRole.Button, new() { Name = "25 lb", Exact = true }).ClickAsync();

        await Expect(suggestion).ToHaveCountAsync(0);
        await Expect(card.Locator(".suggestion-chosen")).ToHaveTextAsync("Today: 25 lb");
        await Expect(card.GetByLabel("Weight (lb)")).ToHaveValueAsync("25");

        await card.GetByRole(AriaRole.Button, new() { Name = "Log set 1" }).ClickAsync();

        await ExpectOneSetLoggedAsync(page, card, "12 × 25 lb");
        await Expect(card.GetByLabel("Weight (lb)")).ToHaveValueAsync("25");
        await Expect(card.Locator(".suggestion, .suggestion-chosen")).ToHaveCountAsync(0);

        // After a reload the choice is the logged weight, and nobody asks again.
        await page.ReloadAsync();
        await ExpectOneSetLoggedAsync(page, card, "12 × 25 lb");
        await Expect(card.Locator(".suggestion")).ToHaveCountAsync(0);
    }

    /// <summary>
    /// #49: sign up and create a Muscle plan that trains today. The first
    /// exercise is the one you're on; pick a starting weight (if it lifts one)
    /// and log its 4 sets. The last button says it finishes the exercise, and
    /// then the card collapses to one "done" line with no logging controls,
    /// except behind "+ Extra set". The next exercise becomes the one you're
    /// on. Every other set but the very last is added to the database; logging
    /// the last one opens "Workout complete" with 20 sets. "Back to today" shows
    /// all 5 exercises done, and opening Today again shows the finish screen
    /// again, where "Preview" opens the next training day.
    /// </summary>
    [Fact]
    public async Task FinishAnExercise_ItCollapses_AndTheLastSetOfTheDayShowsWorkoutComplete()
    {
        var page = await browser.NewPageAsync();
        var email = $"browser-{Guid.NewGuid():N}@example.test";
        await SignUpAndCreateMusclePlanTrainingTodayAsync(page, email);
        await page.GetByRole(AriaRole.Link, new() { Name = "Today" }).ClickAsync();

        var cards = page.Locator(".exercise-card");
        await Expect(cards).ToHaveCountAsync(5);
        var weighted = new List<bool>();
        for (var i = 0; i < 5; i++)
        {
            weighted.Add(await cards.Nth(i).Locator(".no-weight").CountAsync() > 0);
        }

        var first = cards.First;
        await Expect(first).ToHaveClassAsync(new Regex(@"\bactive\b"));
        if (weighted[0])
        {
            await first.GetByRole(AriaRole.Group, new() { Name = "Starting weight" }).GetByRole(AriaRole.Button).First.ClickAsync();
        }

        for (var set = 1; set <= 3; set++)
        {
            await first.GetByRole(AriaRole.Button, new() { Name = $"Log set {set}", Exact = true }).ClickAsync();
            await Expect(first.Locator(".logged-set")).ToHaveCountAsync(set);
        }

        await first.GetByRole(AriaRole.Button, new() { Name = "Log set 4 · finishes this exercise" }).ClickAsync();

        await Expect(first).ToHaveClassAsync(new Regex(@"\bdone\b"));
        await Expect(first.Locator(".done-summary")).ToHaveTextAsync(new Regex(@"^4 × 12( @ [\d.]+ lb)? · done$"));
        await Expect(first.GetByRole(AriaRole.Button, new() { Name = "Log set" })).ToHaveCountAsync(0);
        await Expect(cards.Nth(1)).ToHaveClassAsync(new Regex(@"\bactive\b"));
        await Expect(page.Locator(".sets-progress")).ToHaveTextAsync("4 of 20 sets done · 1 of 5 exercises");

        await first.GetByRole(AriaRole.Button, new() { Name = "Extra set of" }).ClickAsync();
        await Expect(first.GetByRole(AriaRole.Button, new() { Name = "Log set 5" })).ToBeVisibleAsync();

        // Every set of exercises 2 to 5, except the last one of exercise 5.
        var rest = new List<(Guid ExerciseId, int Sets, decimal? WeightLb)>();
        for (var i = 1; i < 5; i++)
        {
            var id = Guid.Parse((await cards.Nth(i).GetAttributeAsync("data-exercise-id"))!);
            rest.Add((id, i == 4 ? 3 : 4, weighted[i] ? 20m : null));
        }

        await AddTodaysSetsAsync(email, rest);
        await page.ReloadAsync();
        var lastCard = cards.Nth(4);
        await Expect(lastCard).ToHaveClassAsync(new Regex(@"\bactive\b"));
        await lastCard.GetByRole(AriaRole.Button, new() { Name = "Log set 4 · finishes this exercise" }).ClickAsync();

        await ExpectWorkoutCompleteAsync(page);

        await page.GetByRole(AriaRole.Button, new() { Name = "Back to today" }).ClickAsync();
        await Expect(page.Locator(".exercise-card.done")).ToHaveCountAsync(5);
        await Expect(page.Locator(".sets-progress")).ToHaveTextAsync("20 of 20 sets done · 5 of 5 exercises");

        // Opening Today again shows the finish screen again; "Preview" opens the next training day.
        await page.ReloadAsync();
        await ExpectWorkoutCompleteAsync(page);
        await page.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Preview ") }).ClickAsync();
        await Expect(page.Locator(".eyebrow")).ToContainTextAsync("Preview · ");
        await Expect(page.Locator(".preview-item")).ToHaveCountAsync(5);
        await page.GetByRole(AriaRole.Button, new() { Name = "Back to today" }).ClickAsync();
        await ExpectWorkoutCompleteAsync(page);
    }

    /// <summary>
    /// #49: the week strip runs Monday to Sunday and marks today. With a plan
    /// that trains today, tomorrow and 3 days from now, the coming-up training
    /// days this week are buttons; tapping tomorrow previews its workout,
    /// read-only (no log buttons), and "Back to today" returns. On a Sunday
    /// the browser's clock moves to Saturday or Monday, so tomorrow is in the
    /// same week (the app accepts a date within a day of its UTC date).
    /// </summary>
    [Fact]
    public async Task FromTheWeekStrip_PreviewTomorrowsWorkout()
    {
        var page = await browser.NewPageAsync();
        var email = $"browser-{Guid.NewGuid():N}@example.test";
        var today = DateTime.Now.Date;
        if (today.DayOfWeek == DayOfWeek.Sunday)
        {
            // Saturday or Monday, whichever is within a day of the server's UTC date.
            today = Math.Abs((today.AddDays(-1) - DateTime.UtcNow.Date).Days) <= 1 ? today.AddDays(-1) : today.AddDays(1);
            await page.Clock.InstallAsync(new() { TimeDate = today.Add(DateTime.Now.TimeOfDay) });
        }

        await SignUpAndCreateMusclePlanAsync(page, email, today, 0, 1, 3);
        await page.GetByRole(AriaRole.Link, new() { Name = "Today" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync("Full body");

        var strip = page.GetByRole(AriaRole.List, new() { Name = "This week" });
        await Expect(strip.GetByRole(AriaRole.Listitem)).ToHaveCountAsync(7);
        await Expect(strip.Locator("[aria-current=date]")).ToHaveAttributeAsync("aria-label", $"{Long(today)}: today");
        var sunday = today.AddDays(6 - (((int)today.DayOfWeek + 6) % 7));
        var comingUp = (today.AddDays(1) <= sunday ? 1 : 0) + (today.AddDays(3) <= sunday ? 1 : 0);
        await Expect(strip.GetByRole(AriaRole.Button)).ToHaveCountAsync(comingUp);

        var tomorrow = today.AddDays(1);
        await strip.GetByRole(AriaRole.Button, new() { Name = $"Preview {Long(tomorrow)}" }).ClickAsync();

        await Expect(page.Locator(".eyebrow")).ToHaveTextAsync($"Preview · {tomorrow.ToString("dddd, MMM d", English)}");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync("Full body");
        await Expect(page.Locator(".preview-item")).ToHaveCountAsync(5);
        await Expect(page.Locator(".preview-item .exercise-dose")).ToHaveTextAsync(Enumerable.Repeat("4 × 8–12", 5).ToArray());
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Log set" })).ToHaveCountAsync(0);

        // #61: a tap away from the name outlines the exercise's muscles, and a second one clears them.
        var dose = page.Locator(".preview-item .preview-dose").First;
        await dose.ClickAsync();
        await Expect(page.Locator(".preview-item.picked")).ToHaveCountAsync(1);
        await Expect(page.Locator(".muscle-map g.muscle.outlined").First).ToBeVisibleAsync();
        await dose.ClickAsync();
        await Expect(page.Locator(".muscle-map g.muscle.outlined")).ToHaveCountAsync(0);

        await page.GetByRole(AriaRole.Button, new() { Name = "Back to today" }).ClickAsync();
        await Expect(page.Locator(".exercise-card")).ToHaveCountAsync(5);
        await Expect(page.Locator(".sets-progress")).ToContainTextAsync("0 of 20 sets done");
    }

    /// <summary>
    /// Tapping an earlier day on the week strip shows what was logged that
    /// day, read-only, and "Back to today" returns. On a Monday the browser's
    /// clock moves to Tuesday, so yesterday is in the same week.
    /// </summary>
    [Fact]
    public async Task FromTheWeekStrip_LookBackAtYesterdaysWorkout()
    {
        var page = await browser.NewPageAsync();
        var email = $"browser-{Guid.NewGuid():N}@example.test";
        var today = DateTime.Now.Date;
        if (today.DayOfWeek == DayOfWeek.Monday)
        {
            today = today.AddDays(1);
            if (Math.Abs((today - DateTime.UtcNow.Date).Days) > 1)
            {
                return; // Far ahead of UTC early on a Monday: the app won't accept Tuesday yet.
            }

            await page.Clock.InstallAsync(new() { TimeDate = today.Add(DateTime.Now.TimeOfDay) });
        }

        var yesterday = today.AddDays(-1);
        await SignUpAndCreateMusclePlanAsync(page, email, today, -1, 0);

        // Start the plan a week earlier, so yesterday was a training day, and log 4 sets then.
        var exerciseId = Guid.Empty;
        await browser.WithDatabaseAsync(async db =>
        {
            var userId = await db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync();
            var plan = await db.WorkoutPlans.Include(p => p.Days).ThenInclude(d => d.Exercises).SingleAsync(p => p.UserId == userId);
            plan.StartsOn = DateOnly.FromDateTime(today.AddDays(-7));
            exerciseId = plan.Days.Single(d => d.DayOfWeek == yesterday.DayOfWeek).Exercises.OrderBy(e => e.Order).First().ExerciseId;
            await db.SaveChangesAsync();
        });
        await AddEarlierWorkoutAsync(email, exerciseId, DateOnly.FromDateTime(yesterday), 20m);

        await page.GetByRole(AriaRole.Link, new() { Name = "Today", Exact = true }).ClickAsync();
        var strip = page.GetByRole(AriaRole.List, new() { Name = "This week" });
        await strip.GetByRole(AriaRole.Button, new() { Name = $"Show {Long(yesterday)}: done" }).ClickAsync();

        await Expect(page.Locator(".past-day .eyebrow")).ToHaveTextAsync(yesterday.ToString("dddd, MMM d", English));
        await Expect(page.Locator(".day-badge")).ToHaveTextAsync("Partly done");
        await Expect(page.Locator(".past-exercise")).ToHaveCountAsync(1);
        await Expect(page.Locator(".past-set")).ToHaveCountAsync(4);
        await page.Locator(".past-set").First.ClickAsync();
        await Expect(page.Locator(".past-exercise.picked")).ToHaveCountAsync(1);
        await Expect(page.Locator(".muscle-map g.muscle.outlined").First).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Log set" })).ToHaveCountAsync(0);

        await page.GetByRole(AriaRole.Button, new() { Name = "Back to today" }).ClickAsync();
        await Expect(page.Locator(".exercise-card")).ToHaveCountAsync(5);
    }

    /// <summary>
    /// #23: with a set logged, Today shows a 1-day streak, and History lists
    /// the workout and the exercise's progress.
    /// </summary>
    [Fact]
    public async Task LogASet_ThenTheStreakAndHistoryShowIt()
    {
        var page = await browser.NewPageAsync();
        var email = $"browser-{Guid.NewGuid():N}@example.test";
        await SignUpAndCreateMusclePlanTrainingTodayAsync(page, email);
        await TabBar(page).GetByRole(AriaRole.Link, new() { Name = "History" }).ClickAsync();
        await Expect(page.GetByText("No workouts yet.")).ToBeVisibleAsync();
        await TabBar(page).GetByRole(AriaRole.Link, new() { Name = "Today" }).ClickAsync();
        await Expect(page.Locator(".exercise-card")).ToHaveCountAsync(5);
        await AddEarlierWorkoutAsync(email, await FirstWeightedExerciseIdAsync(page), DateOnly.FromDateTime(DateTime.Now.Date), 20m);

        await page.ReloadAsync();
        await Expect(page.Locator(".streak")).ToHaveTextAsync("1-day streak");
        await page.Locator(".streak").ClickAsync();

        var workouts = page.GetByRole(AriaRole.List, new() { Name = "Workouts" });
        await Expect(workouts.GetByRole(AriaRole.Listitem)).ToHaveCountAsync(1);
        await Expect(workouts).ToContainTextAsync("4 sets · 960 lb lifted");
        await page.GetByRole(AriaRole.Button, new() { Name = "Exercises" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.List, new() { Name = "Exercise progress" })).ToContainTextAsync("Best 20 lb · 960 lb lifted · 1 workout");
    }

    /// <summary>#22: add a run on Today, change it, see it in History, then delete it.</summary>
    [Fact]
    public async Task AddCardio_ChangeIt_SeeItInHistory_AndDeleteIt()
    {
        var page = await browser.NewPageAsync();
        await SignUpAndCreateMusclePlanTrainingTodayAsync(page, $"browser-{Guid.NewGuid():N}@example.test");
        await TabBar(page).GetByRole(AriaRole.Link, new() { Name = "Today" }).ClickAsync();

        await page.GetByRole(AriaRole.Button, new() { Name = "Add cardio" }).ClickAsync();
        await page.GetByLabel("Minutes").FillAsync("30");
        await page.GetByLabel("Distance").FillAsync("3.1");
        await page.GetByRole(AriaRole.Button, new() { Name = "Save cardio" }).ClickAsync();
        var entries = page.GetByRole(AriaRole.List, new() { Name = "Cardio entries" });
        await Expect(entries).ToContainTextAsync("Running · 30 min · 3.1 mi");
        await Expect(page.Locator(".streak")).ToHaveTextAsync("1-day streak");

        await entries.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Edit ") }).ClickAsync();
        await page.GetByLabel("Minutes").FillAsync("35");
        await page.GetByRole(AriaRole.Button, new() { Name = "Save cardio" }).ClickAsync();
        await Expect(entries).ToContainTextAsync("Running · 35 min · 3.1 mi");

        await TabBar(page).GetByRole(AriaRole.Link, new() { Name = "History" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.List, new() { Name = "Workouts" })).ToContainTextAsync("Running · 35 min · 3.1 mi");

        await TabBar(page).GetByRole(AriaRole.Link, new() { Name = "Today" }).ClickAsync();
        await entries.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Delete ") }).ClickAsync();
        await Expect(entries).ToHaveCountAsync(0);
        await Expect(page.Locator(".streak")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task TheMuscleMap_ShowsThePlan_AndTappingAMuscleHighlightsItsExercises()
    {
        var page = await browser.NewPageAsync();
        await SignUpAndCreateMusclePlanTrainingTodayAsync(page, $"map-{Guid.NewGuid():N}@example.test");
        await TabBar(page).GetByRole(AriaRole.Link, new() { Name = "Today" }).ClickAsync();
        var map = page.GetByRole(AriaRole.Region, new() { Name = "Muscle map" });
        await Expect(map).ToContainTextAsync("Planned");

        var worked = map.Locator("g.heat-main[data-muscle]").First;
        await worked.FocusAsync();
        await page.Keyboard.PressAsync("Enter");

        await Expect(map.GetByRole(AriaRole.Status)).ToContainTextAsync("main focus");
        await Expect(page.Locator(".exercise-card.picked").First).ToBeVisibleAsync();
        await map.GetByRole(AriaRole.Button, new() { Name = "Clear" }).ClickAsync();
        await Expect(page.Locator(".exercise-card.picked, .exercise-card.dimmed")).ToHaveCountAsync(0);
    }

    /// <summary>
    /// #61: tapping anywhere on a card, not just its name, outlines the
    /// exercise's muscles on the map, and tapping again clears it. The
    /// controls on a card keep their own job.
    /// </summary>
    [Fact]
    public async Task TappingAnExerciseCard_OutlinesItsMuscles_ButItsControlsDont()
    {
        var page = await browser.NewPageAsync();
        await SignUpAndCreateMusclePlanTrainingTodayAsync(page, $"tap-{Guid.NewGuid():N}@example.test");
        await TabBar(page).GetByRole(AriaRole.Link, new() { Name = "Today" }).ClickAsync();
        var outlined = page.Locator(".muscle-map g.muscle.outlined");
        var picked = page.Locator(".exercise-card.picked");
        await Expect(page.Locator(".exercise-card")).ToHaveCountAsync(5);

        var weighted = page.Locator($".exercise-card[data-exercise-id='{await FirstWeightedExerciseIdAsync(page)}']");

        // Picking a starting weight on a coming-up card opens it and leaves it highlighted.
        var other = page.Locator(".exercise-card:not(.active)").Filter(new() { Has = page.Locator(".quick-picks") }).Last;
        var otherCard = page.Locator($".exercise-card[data-exercise-id='{await other.GetAttributeAsync("data-exercise-id")}']");
        await otherCard.GetByRole(AriaRole.Button, new() { Name = "20 lb", Exact = true }).ClickAsync();
        await Expect(otherCard).ToHaveClassAsync(new Regex(@"\bactive\b.*\bpicked\b"));

        // Opening another card moves the highlight to it, and a tap on it clears it.
        await OpenAsync(weighted);
        await Expect(weighted).ToHaveClassAsync(new Regex(@"\bpicked\b"));
        await weighted.Locator(".exercise-meta").ClickAsync();
        await Expect(picked).ToHaveCountAsync(0);

        // The card's controls don't highlight it.
        await weighted.GetByRole(AriaRole.Button, new() { Name = "20 lb", Exact = true }).ClickAsync();
        await weighted.GetByRole(AriaRole.Spinbutton).First.ClickAsync();
        await Expect(picked).ToHaveCountAsync(0);

        await weighted.Locator(".exercise-meta").ClickAsync();
        await Expect(picked).ToHaveCountAsync(1);
        await Expect(outlined.First).ToBeVisibleAsync();

        // Logging a set leaves the card selected.
        await weighted.GetByRole(AriaRole.Button, new() { Name = "Log set 1" }).ClickAsync();
        await Expect(weighted.Locator(".logged-set")).ToHaveCountAsync(1);
        await Expect(picked).ToHaveCountAsync(1);

        await weighted.Locator(".exercise-meta").ClickAsync();
        await Expect(picked).ToHaveCountAsync(0);
        await Expect(outlined).ToHaveCountAsync(0);

        // The name is still a button for the keyboard, and one press selects once.
        await weighted.Locator(".name-button").FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await Expect(picked).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task LogASetOffline_ItSurvivesAReload_AndSyncsAfterReconnecting()
    {
        var page = await browser.NewPageAsync();
        await SignUpAndCreateMusclePlanTrainingTodayAsync(page, $"offline-{Guid.NewGuid():N}@example.test");
        await TabBar(page).GetByRole(AriaRole.Link, new() { Name = "Today" }).ClickAsync();
        await Expect(page.GetByText("0 of 20 sets done")).ToBeVisibleAsync();

        // The app's own files still load; only the server's data is cut off.
        await page.RouteAsync("**/api/**", route => route.AbortAsync());
        var card = page.Locator(".exercise-card.active");
        await card.GetByRole(AriaRole.Button, new() { Name = "20 lb", Exact = true }).ClickAsync();
        await card.GetByRole(AriaRole.Button, new() { Name = "Log set 1" }).ClickAsync();
        await Expect(page.GetByText("1 set change saved on this device")).ToBeVisibleAsync();

        await page.ReloadAsync();
        await Expect(page.GetByText("1 of 20 sets done")).ToBeVisibleAsync();
        await Expect(page.GetByText("You're offline.")).ToBeVisibleAsync();

        await page.UnrouteAsync("**/api/**");
        await page.ReloadAsync();
        await Expect(page.GetByText("1 of 20 sets done")).ToBeVisibleAsync();
        await Expect(page.GetByText("waiting to sync")).ToHaveCountAsync(0);
    }

    /// <summary>
    /// #106: the reps typed for a set are filled in for the next one, also when
    /// logged offline, and the next time the exercise is done.
    /// </summary>
    [Fact]
    public async Task ChangedReps_AreKeptForTheNextSet_AndTheNextTime()
    {
        var page = await browser.NewPageAsync();
        var email = $"reps-{Guid.NewGuid():N}@example.test";
        await SignUpAndCreateMusclePlanTrainingTodayAsync(page, email);
        await TabBar(page).GetByRole(AriaRole.Link, new() { Name = "Today" }).ClickAsync();
        var card = page.Locator($".exercise-card[data-exercise-id='{await FirstWeightedExerciseIdAsync(page)}']");
        await OpenAsync(card);
        var reps = card.Locator(".set-fields").GetByLabel("Reps");
        await card.GetByLabel("Weight (lb)").FillAsync("20");
        await reps.FillAsync("10");
        await card.GetByRole(AriaRole.Button, new() { Name = "Log set 1" }).ClickAsync();
        await Expect(card.GetByRole(AriaRole.Button, new() { Name = "Log set 2" })).ToBeVisibleAsync();
        await Expect(reps).ToHaveValueAsync("10");

        // Offline, the next set keeps the new number too.
        await page.RouteAsync("**/api/**", route => route.AbortAsync());
        await reps.FillAsync("9");
        await card.GetByRole(AriaRole.Button, new() { Name = "Log set 2" }).ClickAsync();
        await Expect(card.GetByRole(AriaRole.Button, new() { Name = "Log set 3" })).ToBeVisibleAsync();
        await Expect(reps).ToHaveValueAsync("9");
        await page.UnrouteAsync("**/api/**");
        await page.ReloadAsync();
        await Expect(page.GetByText("waiting to sync")).ToHaveCountAsync(0);
        await Expect(reps).ToHaveValueAsync("9");

        // Move today's workout to last week: the next time follows it set by set.
        await browser.WithDatabaseAsync(async db =>
        {
            var userId = await db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync();
            var session = await db.WorkoutSessions.SingleAsync(s => s.UserId == userId);
            session.Date = session.Date.AddDays(-7);
            await db.SaveChangesAsync();
        });
        await page.ReloadAsync();
        await OpenAsync(card);
        await Expect(reps).ToHaveValueAsync("10");
        await card.GetByRole(AriaRole.Button, new() { Name = "Log set 1" }).ClickAsync();
        await Expect(card.GetByRole(AriaRole.Button, new() { Name = "Log set 2" })).ToBeVisibleAsync();
        await Expect(reps).ToHaveValueAsync("9");
    }

    private static readonly System.Globalization.CultureInfo English = System.Globalization.CultureInfo.GetCultureInfo("en-US");

    private static string Long(DateTime date) => date.ToString("dddd, MMMM d", English);

    private static async Task ExpectWorkoutCompleteAsync(IPage page)
    {
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Workout complete" })).ToBeVisibleAsync();
        await Expect(page.GetByText("Great job. All 20 sets of Full body, done.")).ToBeVisibleAsync();
        await Expect(page.Locator(".stat dd").First).ToHaveTextAsync("20");
        await Expect(page.Locator(".streak")).ToHaveTextAsync("1-day streak");
    }

    /// <summary>Adds sets to the user's workout today, straight into the database: a number of 12-rep sets per exercise.</summary>
    private Task AddTodaysSetsAsync(string email, IEnumerable<(Guid ExerciseId, int Sets, decimal? WeightLb)> exercises) =>
        browser.WithDatabaseAsync(async db =>
        {
            var userId = await db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync();
            var date = DateOnly.FromDateTime(DateTime.Now.Date);
            var session = await db.WorkoutSessions.SingleAsync(s => s.UserId == userId && s.Date == date);
            var now = DateTimeOffset.UtcNow;
            foreach (var (exerciseId, sets, weightLb) in exercises)
            {
                for (var set = 1; set <= sets; set++)
                {
                    db.SetLogs.Add(new SetLog
                    {
                        Id = Guid.NewGuid(),
                        UserId = userId,
                        WorkoutSessionId = session.Id,
                        ExerciseId = exerciseId,
                        SetNumber = set,
                        Reps = 12,
                        WeightLb = weightLb,
                        CompletedAt = now,
                        UpdatedAt = now,
                    });
                }
            }

            await db.SaveChangesAsync();
        });

    /// <summary>
    /// Adds a finished workout on an earlier day for the user: 4 sets of 12
    /// reps of one exercise at one weight.
    /// </summary>
    private Task AddEarlierWorkoutAsync(string email, Guid exerciseId, DateOnly date, decimal weightLb) =>
        browser.WithDatabaseAsync(async db =>
        {
            var userId = await db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync();
            var now = DateTimeOffset.UtcNow;
            var session = new WorkoutSession { Id = Guid.NewGuid(), UserId = userId, Date = date, StartedAt = now };
            db.WorkoutSessions.Add(session);
            for (var set = 1; set <= 4; set++)
            {
                db.SetLogs.Add(new SetLog
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    WorkoutSessionId = session.Id,
                    ExerciseId = exerciseId,
                    SetNumber = set,
                    Reps = 12,
                    WeightLb = weightLb,
                    CompletedAt = now,
                    UpdatedAt = now,
                });
            }

            await db.SaveChangesAsync();
        });

    private static Task SignUpAndCreateMusclePlanTrainingTodayAsync(IPage page, string email) =>
        SignUpAndCreateMusclePlanAsync(page, email, DateTime.Now.Date, 0, 2, 4);

    /// <summary>Signs up and creates a Muscle plan with dumbbells that trains on today plus each offset.</summary>
    private static async Task SignUpAndCreateMusclePlanAsync(IPage page, string email, DateTime today, params int[] offsets)
    {
        var trainingDays = offsets.Select(o => today.AddDays(o).DayOfWeek).ToHashSet();

        await page.GotoAsync("register");
        await page.GetByLabel("Email").FillAsync(email);
        await page.GetByLabel("Password").FillAsync(Password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();
        await page.GetByRole(AriaRole.Link, new() { Name = "Create your plan" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Create your plan" })).ToBeVisibleAsync();
        await page.GetByLabel("Muscle: build size").CheckAsync();
        foreach (var day in Enum.GetValues<DayOfWeek>())
        {
            await page.GetByLabel(day.ToString(), new() { Exact = true }).SetCheckedAsync(trainingDays.Contains(day));
        }

        await page.GetByLabel("Dumbbell", new() { Exact = true }).CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Create plan" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("Your new plan starts today");
    }

    private static async Task ExpectOneSetLoggedAsync(IPage page, ILocator card, string set)
    {
        await Expect(page.Locator(".sets-progress")).ToContainTextAsync("1 of 20 sets done");
        await Expect(card.Locator(".logged-set")).ToHaveCountAsync(1);
        await Expect(card.Locator(".logged-set .set-value")).ToHaveTextAsync(set);
        await Expect(card.Locator(".card-progress")).ToHaveTextAsync("Set 2 of 4");
    }

    /// <summary>Picks a weight unit in Settings, saves, and goes back to Today.</summary>
    private static async Task SwitchWeightUnitAsync(IPage page, string unit)
    {
        await TabBar(page).GetByRole(AriaRole.Link, new() { Name = "Settings" }).ClickAsync();
        await page.GetByLabel(unit).CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Status)).ToHaveTextAsync("Saved.");
        await TabBar(page).GetByRole(AriaRole.Link, new() { Name = "Today" }).ClickAsync();
    }

    private static ILocator TabBar(IPage page) => page.GetByRole(AriaRole.Navigation, new() { Name = "Main" });

    /// <summary>The library ID of the first exercise on Today that lifts a weight (it says "no weight yet").</summary>
    private static async Task<Guid> FirstWeightedExerciseIdAsync(IPage page)
    {
        var card = page.Locator(".exercise-card").Filter(new() { Has = page.Locator(".no-weight") }).First;
        return Guid.Parse((await card.GetAttributeAsync("data-exercise-id"))!);
    }

    /// <summary>Makes a coming-up exercise card the one you're on (it may already be).</summary>
    private static async Task OpenAsync(ILocator card)
    {
        var open = card.Locator(".exercise-open");
        if (await open.CountAsync() > 0)
        {
            await open.ClickAsync();
        }

        await Expect(card).ToHaveClassAsync(new Regex(@"\bactive\b"));
    }

    private static async Task ExpectPlanStartedTodayAsync(IPage page)
    {
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Current plan" })).ToBeVisibleAsync();
        await Expect(page.GetByText("Muscle focus, 3 days a week. Started today")).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Monday · Full body" })).ToBeVisibleAsync();
        await Expect(page.Locator(".exercise-dose").First).ToHaveTextAsync("4 × 8–12");
    }

    private static async Task ExpectKgAndKmAsync(IPage page)
    {
        await Expect(page.GetByLabel("Kilograms (kg)")).ToBeCheckedAsync();
        await Expect(page.GetByLabel("Kilometers (km)")).ToBeCheckedAsync();
    }
}
