# Workout Tracker

A daily workout tracker. Each user gets a custom plan built from an exercise library by rules, not AI. The app shows what to do each day, lets you log sets with one click, and tracks progress and streaks.

> **Status:** The features below are built and running on a staging site for the maintainer. There is no production site yet.

## Features

**Working out**
- A daily workout view with sets, reps and weight
- One-click logging, with the option to change weight or reps; your reps are remembered
- Weight suggestions based on earlier sessions
- A muscle map for each workout, and drawings showing how to do many of the exercises
- Swap an exercise for today only
- Cardio logging for running, cycling and walking

**Plans**
- Plans built by rules from an exercise library, based on your focus, training days, equipment and workout length
- Edit your plan, or regenerate it; a new plan starts the next day
- Suggest your own exercises, reviewed by the maintainer before they go live

**Progress and account**
- History and a streak counter
- Pounds or kilograms, miles or kilometers
- Installable as an app on your phone, with set logging that works offline
- Download your data or delete your account

**Running it**
- Invite codes while sign-ups are closed
- [Database backups](docs/backups.md) and [server error alerts](docs/error-alerts.md), both off until their secrets are set

## Tech stack

- **Back end:** ASP.NET Core API on .NET 10
- **Front end:** Blazor WebAssembly, installable as a Progressive Web App
- **Database:** SQLite with Entity Framework Core
- **Auth:** ASP.NET Core Identity (email and password)
- **Hosting:** Docker container on Fly.io
- **CI/CD:** GitHub Actions

Why each of these was chosen is written up in the [architecture decisions](docs/decisions/README.md).

## Project structure

```
src/
  WorkoutTracker.Shared/       Models and DTOs shared by API and front end
  WorkoutTracker.Api/          API, services, repositories, EF Core
  WorkoutTracker.Web/          Blazor WebAssembly front end
tests/
  WorkoutTracker.UnitTests/
  WorkoutTracker.IntegrationTests/
  WorkoutTracker.BrowserTests/
deploy/                        Dockerfile and Fly.io configuration
.github/workflows/             CI and release pipelines
```

## Getting started

### Run in Docker

You need [Docker](https://docs.docker.com/get-docker/) with Compose. From the repository root:

```bash
docker compose -f deploy/docker-compose.yml up --build
```

Open <http://localhost:8080>. The API and the front end are served from the same address; for example, <http://localhost:8080/api/health> checks the API.

The SQLite database is stored in the `data/` folder at the repository root, which is mounted into the container at `/data`. Your data survives container restarts and rebuilds. The folder is ignored by Git.

> **Warning:** stop the container before you open `data/workouttracker.db` with `sqlite3` or a database viewer on your computer. SQLite can't coordinate between your computer and the container. Opening the file while the app runs can corrupt the database, and the app then fails to start with `SQLite Error 26: 'file is not a database'`. If that happens, stop the container and delete the `data/` folder to start fresh. Local data is lost.

To stop the app, press `Ctrl+C`, or run:

```bash
docker compose -f deploy/docker-compose.yml down
```

### Smoke test the Docker image

CI builds the production image and checks it from the outside on every pull request. To run the same check locally:

```bash
deploy/smoke-test.sh
```

It builds `deploy/Dockerfile`, starts a throwaway container with an empty database on port 18080, checks the API and the front end, and removes the container.

### Deploy to Fly.io

The staging site runs on [Fly.io](https://fly.io). The one-time setup (account, app, volume and deploy token) is done by the maintainer; see [docs/fly-io-setup.md](docs/fly-io-setup.md).

The site is https://workout-tracker-staging.fly.dev, in the `lax` (Los Angeles) region, configured in `deploy/fly.toml`. Every merge to `master` deploys there automatically once CI passes (`.github/workflows/deploy-staging.yml`). To deploy by hand, open **Actions** → **Deploy to staging** → **Run workflow**.

### Reset a forgotten password

**By email.** The "Forgot your password?" link appears on the log-in page once a mail server is set up. Any provider with SMTP works. Set these environment variables; on Fly.io use `fly secrets set`, never a committed file:

| Variable | Value |
| --- | --- |
| `Email__Host` | The provider's SMTP server |
| `Email__Port` | `587` (default) or `465` |
| `Email__Username` | SMTP user name |
| `Email__Password` | SMTP password or API key |
| `Email__From` | The sender address the provider allows |
| `Email__PublicUrl` | The site's address, for example `https://workout-tracker-staging.fly.dev/` |

The link works once, for one hour.

**On the server**, without email:

Whoever runs the server can set a new password for an account. The command asks for it twice and doesn't show what you type. It also lifts a lockout and signs out every device.

On the Fly.io staging site, open the site first so the machine is running, then:

```bash
fly ssh console --app workout-tracker-staging --user app --pty -C "dotnet /app/WorkoutTracker.Api.dll reset-password you@example.com"
```

Anywhere else, run `dotnet WorkoutTracker.Api.dll reset-password you@example.com` with the same `ConnectionStrings__Default` the app uses.

### The admin account and reset links

When a friend forgets their password and no mail server is set up, an admin creates a one-time reset link on the **Admin** page and sends it to them. The admin is a separate account, not your workout account, and signing in to it needs a code from an authenticator app.

Create it on the server (on the Fly.io staging site, open the site first so the machine is running):

```bash
fly ssh console --app workout-tracker-staging --user app --pty -C "dotnet /app/WorkoutTracker.Api.dll create-admin admin@example.com"
```

It asks for a password, shows a key to add to your authenticator app, checks one code and then shows recovery codes. Save the password and recovery codes somewhere safe, such as Apple Passwords. Run the same command again if you lose the password or the phone.

To use it, log in with the admin email, enter a code, and the Admin page opens. A reset link works once and expires after 24 hours.

### Inviting a friend

While sign-ups are closed (`Registration__Open = "false"`, as on staging), a friend needs an invite code. Create one on the **Admin** page and send it to them; they type it on the **Sign up** page. A code works once and expires after 7 days. It is shown only when you create it, so if it gets lost, delete it and create another.

### Build and test without Docker

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
dotnet build WorkoutTracker.slnx
dotnet test WorkoutTracker.slnx
```

The tests create and delete their own temporary SQLite files, so they need no setup.

To run the app, set the database connection string in an environment variable. It is never stored in the repository. The app stops at startup with an error if it is missing.

```bash
ConnectionStrings__Default="Data Source=workouttracker.db" dotnet run --project src/WorkoutTracker.Api
```

The database file is created in `src/WorkoutTracker.Api/` and is ignored by Git. The app applies any pending database migrations when it starts.

### Database migrations

The `dotnet ef` tool is pinned in `dotnet-tools.json`. To add a migration after changing the models:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/WorkoutTracker.Api --output-dir Data/Migrations
```

Schema changes need the maintainer's approval before they are merged.

## Formatting and static analysis

Code style is defined in `.editorconfig`.

To format the code:

```bash
dotnet format WorkoutTracker.slnx
```

To check the formatting without changing files, as CI does:

```bash
dotnet format WorkoutTracker.slnx --verify-no-changes
```

Static analysis runs on every build. `Directory.Build.props` turns on the .NET code analyzers at the `latest-recommended` level and enforces the code-style rules from `.editorconfig`. Findings are warnings, and warnings fail the build, so this runs the analyzer across all projects:

```bash
dotnet build WorkoutTracker.slnx
```

## Plan rules

Plans are built by fixed rules, not AI. The rules live in `src/WorkoutTracker.Api/Services/Planning/PlanRules.cs` and the generator in `PlanGenerator.cs` next to it. The generator is pure logic: it takes the exercise library and the user's choices and returns an unsaved plan.

- **Training days:** the user picks 2 to 6 different weekdays. Each picked day becomes a plan day; the others are rest days.
- **Split:** 2–3 days are full body; 4 days alternate upper body and lower body; 5–6 days repeat push, pull, legs. Days are assigned in Monday-first order.
- **Sets and reps by focus:** Strength 5×5, Muscle 4×8–12, Endurance 3×15–20, General 3×10. A planned exercise stores the low end of the range; the range is shown from the plan's focus.
- **Exercises per day by focus:** Strength 4, Muscle 5, General 5, Endurance 6.
- **Equipment choices:** Dumbbell, Barbell, Kettlebell, Machine, Cable, Resistance band, Bench, Squat rack and Pull-up bar. Bodyweight is always included. "Bench" is a bench you can press from (uprights are fine); it also covers incline exercises.
- **Which exercises:** only Approved, strength exercises. An exercise lists every piece of equipment it needs (stored in the `ExerciseEquipment` table; no rows means bodyweight), and is used only when the user has **all** of it. For example, Barbell back squat needs Barbell + Squat rack, Barbell bench press needs Barbell + Bench (no rack), and pull-ups need a Pull-up bar. The user's equipment comes first: bodyweight exercises are used only where nothing with their equipment fits. A user who picks no equipment gets bodyweight exercises.
- **Muscles per day type** (slots in pick order; "/" means either):
  - Full body: quads, chest, lats/upper back, hamstrings/glutes, shoulders, core/full body
  - Upper body: chest, lats/upper back, shoulders, biceps, triceps
  - Lower body and legs: quads, hamstrings, glutes, calves, core, lower back/adductors
  - Push: chest, shoulders, triceps
  - Pull: lats, upper back, biceps, forearms
- **Picking:** each day type has an ordered list of muscle slots (above). The day takes the next exercise for each slot in turn (sorted by name) until it is full, never repeating an exercise in the same day. For each slot it first looks for an unused exercise that needs equipment (all of which the user has), and takes a bodyweight one only when none is left. Days of the same type carry on down the list, so they vary when the library has enough exercises. An optional seed changes where each list starts; the same inputs always give the same plan.
- **Starting weight:** empty. The first session asks for the weight used. Exercises that lift only your body never have one, including ones that need only a bench, squat rack or pull-up bar.
- **Not enough exercises:** a day that cannot be filled gets fewer exercises. A day with no matching exercises at all is an error asking for more equipment. With the seeded library, every day is full, with bodyweight only, dumbbells only, all equipment, or dumbbells + barbell + bench (no rack, pull-up bar or cable).

## Testing

For a plain-English list of what the tests check, written for product managers, see [docs/what-we-test.md](docs/what-we-test.md).

- Unit tests cover pure logic such as plan rules and streaks.
- Integration tests cover anything that touches the database.
- Browser tests cover key flows.
- The full test run must finish within 5 minutes.

### Browser tests

The browser tests in `tests/WorkoutTracker.BrowserTests` start the app on a free localhost port and drive it with [Playwright](https://playwright.dev/dotnet/) in headless Chromium. Install the browser once after building (and again when the Playwright package is updated):

```bash
dotnet build WorkoutTracker.slnx -c Release
pwsh tests/WorkoutTracker.BrowserTests/bin/Release/net10.0/playwright.ps1 install --only-shell chromium
```

Without PowerShell (`pwsh`), run Playwright's own command line with the Node.js copy that comes with the package. Replace `darwin-arm64` with your platform's folder in `.playwright/node`:

```bash
cd tests/WorkoutTracker.BrowserTests/bin/Release/net10.0/.playwright && node/darwin-arm64/node package/cli.js install --only-shell chromium
```

On Linux, add `--with-deps` to also install the system libraries Chromium needs. Then `dotnet test WorkoutTracker.slnx -c Release` runs the browser tests with the rest.

### Journey tests

The journey in #31, "a user's first two weeks", is the checklist for the MVP. It runs through the API in `tests/WorkoutTracker.IntegrationTests/Journeys` (once for a user who starts in lb and once in kg) and, shorter, in the browser. Steps that need a feature that is not built yet are skipped with its issue number. The PR that builds the feature turns its steps on in `JourneyFeatures.cs`.

## Contributing

All changes go through a pull request. Checks run on every new commit: a secrets scan, a formatting check, static analysis, the tests and a Docker smoke test. Changes must be reviewed before they merge into the default branch.

## Privacy

This app stores your account details and workout data. From the settings page you can download your data or delete your account and your data (the admin account is managed on the server). Exercises you suggested that were approved stay in the shared library, without your name. The app has a fuller notice at `/privacy`.

## License

This project is licensed under the MIT License. See [LICENSE](LICENSE) for details.
