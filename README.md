# Workout Tracker

A daily workout tracker. Each user gets a custom plan built from an exercise library by rules, not AI. The app shows what to do each day, lets you log sets with one click, and tracks progress and streaks.

> **Status:** In planning. Code is being built in stages. See the open issues and milestones.

## Features (planned)

- Daily workout view with prescribed sets, reps, and weight
- One-click logging, with the option to adjust weight or reps
- Plans built from a seeded exercise library, based on the focus you choose
- Regenerate your plan at any time; the new plan starts the next day
- Cardio logging for running, cycling, and walking
- Progress history and a streak counter
- Submit your own exercises, reviewed by the maintainer before they go live
- Installable as an app on your phone, with set logging that works offline
- Account deletion from a settings page

## Tech stack

- **Back end:** ASP.NET Core API on .NET 10
- **Front end:** Blazor WebAssembly, installable as a Progressive Web App
- **Database:** SQLite with Entity Framework Core
- **Auth:** ASP.NET Core Identity (email and password)
- **Hosting:** Docker container on Fly.io
- **CI/CD:** GitHub Actions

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

To stop the app, press `Ctrl+C`, or run:

```bash
docker compose -f deploy/docker-compose.yml down
```

### Build and test without Docker

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
dotnet build WorkoutTracker.slnx
dotnet test WorkoutTracker.slnx
dotnet run --project src/WorkoutTracker.Api
```

## Testing

- Unit tests cover pure logic such as plan rules and streaks.
- Integration tests cover anything that touches the database.
- Browser tests cover key flows.
- The full test run must finish within 5 minutes.

## Contributing

All changes go through a pull request. Checks run on every new commit: a secrets scan, tests, and code quality checks. Changes must be reviewed before they merge into the default branch.

## Privacy

This app stores your account details and workout data. You can delete your account and all your data from the settings page.

## License

This project is licensed under the MIT License. See [LICENSE](LICENSE) for details.
