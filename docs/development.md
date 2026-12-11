# Developing Workout Tracker

How to run the app, the tests and the checks on your own computer. CI runs the same checks on every pull request.

## Run in Docker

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

## Smoke test the Docker image

CI builds the production image and checks it from the outside on every pull request. To run the same check locally:

```bash
deploy/smoke-test.sh
```

It builds `deploy/Dockerfile`, starts a throwaway container with an empty database on port 18080, checks the API and the front end, and removes the container.

## Build and test without Docker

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

## Database migrations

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

## Testing

For a plain-English list of what the tests check, written for product managers, see [what-we-test.md](what-we-test.md).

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

The journey in [#31](https://github.com/githubacct54385/workout-tracker/issues/31), "a user's first two weeks", is the checklist for the MVP. It runs through the API in `tests/WorkoutTracker.IntegrationTests/Journeys` (once for a user who starts in lb and once in kg) and, shorter, in the browser. Steps that need a feature that is not built yet are skipped with its issue number. The PR that builds the feature turns its steps on in `JourneyFeatures.cs`.
