# Workout Tracker

[![CI](https://github.com/githubacct54385/workout-tracker/actions/workflows/ci.yml/badge.svg?branch=master)](https://github.com/githubacct54385/workout-tracker/actions/workflows/ci.yml?query=branch%3Amaster) [![Uptime check](https://github.com/githubacct54385/workout-tracker/actions/workflows/uptime-check.yml/badge.svg)](https://github.com/githubacct54385/workout-tracker/actions/workflows/uptime-check.yml) [![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

Workout Tracker is a web app (an installable PWA) that tells you what to do in the gym each day and makes logging it quick. You pick a focus, your training days, how long you have and the equipment you own, and it builds a plan from an exercise library by fixed rules, not AI. Then you log each set with one tap, and it tracks your progress and your streak.

**Live at [workout-tracker-prod.fly.dev](https://workout-tracker-prod.fly.dev).** It is used by its owner and a few friends. Sign-up is by invite code only, so you can't make an account without one. The code is public so you can read it, or run your own copy.

**Status:** in production since December 2026, with a staging site in front of it. Every merge goes to staging; production deploys only when the owner starts and approves it. The site sleeps when nobody is using it, so the first visit after a quiet spell takes a few seconds.

## Screenshots

Sample data only, made up for these pictures.

![Today on a laptop: the Pull workout half done, with the current set, the next exercises, a 12-day streak, the week and a muscle map](docs/screenshots/today-desktop.png)

| Today | History | Progress by exercise |
| --- | --- | --- |
| <img src="docs/screenshots/today-phone.png" alt="Today on a phone: Friday's Pull workout, a 12-day streak, 5 of 20 sets done and a muscle map with the back highlighted" width="240"> | <img src="docs/screenshots/history-phone.png" alt="History on a phone: each workout with its sets, weight lifted, time and exercises" width="240"> | <img src="docs/screenshots/exercises-phone.png" alt="History by exercise on a phone: best weight, total lifted and a bar for each workout" width="240"> |
| **Create a plan** | **Your plan** | |
| <img src="docs/screenshots/plan-create-phone.png" alt="Creating a plan: focus, training days and time per workout" width="240"> | <img src="docs/screenshots/plan-phone.png" alt="The plan: Monday Push and Tuesday Pull, with sets and reps for each exercise" width="240"> | |

## What it does

- **Today:** the day's workout with sets, reps and weight. Log a set with one tap, or change the weight or reps first. It suggests weights from earlier sessions and remembers your reps.
- **See the work:** a muscle map for every workout, and drawings that show how to do many of the exercises.
- **Plans:** built by rules from your focus (strength, muscle, endurance or general), 2 to 6 training days, workout length and equipment. Edit a plan, swap an exercise for today only, or build a new plan that starts the next day. The rules are in [docs/plan-rules.md](docs/plan-rules.md).
- **Cardio:** log running, cycling and walking. It counts toward your streak.
- **History:** every workout, progress for each exercise, and a streak counter.
- **Your units:** pounds or kilograms, miles or kilometers.
- **On your phone:** install it like an app. Logging sets keeps working with no signal and syncs when you're back online.
- **Your data:** download it or delete your account from Settings. Each person sees only their own records.
- **Suggest an exercise:** the owner reviews it before it joins the shared library.

## What I would point to

- **Plans by rules, not AI.** The same choices always give the same plan, and the rules are short enough to read in one sitting ([decision 0004](docs/decisions/0004-rules-based-plans.md), [plan rules](docs/plan-rules.md)).
- **Each person's data stays theirs.** Every query is scoped to the signed-in user, and integration tests check that one user can't see or change another's records ([decision 0005](docs/decisions/0005-cookie-sign-in-and-data-isolation.md)).
- **Logging that works offline.** Sets logged with no signal are kept on the phone and synced later, without duplicates ([decision 0007](docs/decisions/0007-offline-logging-and-sync.md)).
- **A manual, approved release.** Merging deploys to staging. Production deploys only when the owner starts the workflow and approves it ([decision 0011](docs/decisions/0011-production-site.md)).
- **Backups and alerts from day one.** Litestream copies the database to Cloudflare R2 within seconds, Sentry reports server errors, and an hourly check makes sure the site answers ([backups](docs/backups.md), [error alerts](docs/error-alerts.md), [decision 0012](docs/decisions/0012-hourly-uptime-check.md)).
- **Tests a product manager can read.** [What we test](docs/what-we-test.md) explains every check in plain English, and a journey test walks through a new user's first two weeks.

## Tech stack

| Part | Choice | Why |
| --- | --- | --- |
| API | ASP.NET Core on .NET 10, with services and repositories | One server serves the API and the front end ([0001](docs/decisions/0001-api-and-blazor-webassembly.md), [0003](docs/decisions/0003-services-and-repositories.md)) |
| Front end | Blazor WebAssembly, installable as a PWA | C# on both sides, and it installs on a phone ([0001](docs/decisions/0001-api-and-blazor-webassembly.md)) |
| Database | SQLite with Entity Framework Core | One small file on one machine is enough for a few people ([0002](docs/decisions/0002-sqlite-and-ef-core.md)) |
| Sign-in | ASP.NET Core Identity, email and password, cookies | Built in, and invite codes keep sign-up closed ([0005](docs/decisions/0005-cookie-sign-in-and-data-isolation.md)) |
| Hosting | Docker on Fly.io, staging and production, both sleep when idle | Cheap for a site that is quiet most of the day ([0006](docs/decisions/0006-fly-io-staging.md), [0011](docs/decisions/0011-production-site.md)) |
| Backups | Litestream to Cloudflare R2 | Continuous copies of SQLite, kept for 30 days ([0008](docs/decisions/0008-litestream-backups-to-r2.md)) |
| Error alerts | Sentry | An email when the server fails ([0010](docs/decisions/0010-error-alerts-with-sentry.md)) |
| Tests | xUnit, Playwright for .NET | Unit, integration and browser tests in under 5 minutes ([0009](docs/decisions/0009-test-layers-and-time-budget.md)) |
| Delivery | GitHub Actions | CI on every pull request, staging on every merge, production on approval |

Every decision, with its reasons and downsides, is in [docs/decisions](docs/decisions/README.md).

## Run it locally

With [Docker](https://docs.docker.com/get-docker/) and Compose, from the repository root:

```bash
docker compose -f deploy/docker-compose.yml up --build
```

Open <http://localhost:8080> and sign up. Sign-up is open on your own copy; only the hosted sites need an invite code. The database is kept in the git-ignored `data/` folder. Stop the container before you open that file in a database viewer, or it can be corrupted.

Or with the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0):

```bash
dotnet build WorkoutTracker.slnx
dotnet test WorkoutTracker.slnx
ConnectionStrings__Default="Data Source=workouttracker.db" dotnet run --project src/WorkoutTracker.Api
```

The connection string always comes from an environment variable, never from a file in the repository.

## Read next

| Document | What it covers |
| --- | --- |
| [docs/development.md](docs/development.md) | Running the app, the tests, the browser tests, formatting, static analysis and migrations |
| [docs/what-we-test.md](docs/what-we-test.md) | What the tests check, in plain English |
| [docs/plan-rules.md](docs/plan-rules.md) | Exactly how a plan is built |
| [docs/decisions](docs/decisions/README.md) | Why each technical choice was made |
| [docs/running-the-site.md](docs/running-the-site.md) | Password resets, the admin account and invite codes |
| [docs/production-setup.md](docs/production-setup.md) | Setting up the production site on Fly.io |
| [docs/fly-io-setup.md](docs/fly-io-setup.md) | Setting up the staging site on Fly.io |
| [docs/backups.md](docs/backups.md) | Database backups to R2, and how to restore one |
| [docs/error-alerts.md](docs/error-alerts.md) | Server error alerts with Sentry |
| [CLAUDE.md](CLAUDE.md) | Working rules for contributors and AI coding agents |

## How changes reach production

1. Branch from `master` and open a pull request. CI runs a secrets scan, a formatting check, static analysis, the tests and a Docker smoke test.
2. The owner reviews it, then merges.
3. A merge deploys to the staging site, https://workout-tracker-staging.fly.dev, once CI passes.
4. The owner starts **Deploy to production** in GitHub Actions and approves it.

The production app name, deploy token, backup bucket and Sentry settings live only in GitHub and Fly.io secrets, never in the repository. The full setup, including backups, is in [docs/production-setup.md](docs/production-setup.md).

## Project structure

```
src/
  WorkoutTracker.Shared/       Models, DTOs and unit conversion
  WorkoutTracker.Api/          API, services, repositories, EF Core and the plan rules
  WorkoutTracker.Web/          Blazor WebAssembly front end
tests/
  WorkoutTracker.UnitTests/
  WorkoutTracker.IntegrationTests/
  WorkoutTracker.BrowserTests/
deploy/                        Dockerfile, Fly.io config, Litestream config and the smoke test
docs/                          Guides, decisions and screenshots
```

## Privacy

The app stores your email, your password in a scrambled form, your settings, plans, workouts and cardio, and any exercises you suggest. There are no ads or tracking. Other users can't see your account or workouts. From Settings you can download your data or delete your account; copies in the server backups last about 30 more days. Exercises you suggested that were approved stay in the shared library, without your name. The full notice is at [/privacy](https://workout-tracker-prod.fly.dev/privacy) on the site.

No real data is stored in this repository. Tests and screenshots use made-up data.

## License

[MIT](LICENSE)
