# Workout Tracker: notes for Claude and other coding agents

## Language
Write **American English** everywhere: code, identifiers, comments, UI text, docs, tests, commit messages, and pull request and issue text.

- color, gray, behavior, favor, honor (not colour, grey, behaviour, favour, honour)
- analyze, analyzer, organize, initialize, serialize, summarize, prioritize (not -yse or -ise)
- meter, kilometer, center (not metre, kilometre, centre)
- license (noun and verb), catalog, program, artifact, canceled, labeled, modeled
- "while", not "whilst"

Product names keep their own spelling (for example the .NET "code analysis" settings).

## Ground rules from the maintainer
- Never commit directly to `master`. Create a branch for each issue and open a pull request. The maintainer reviews every pull request before it merges. Never merge one yourself.
- Use standard .NET conventions: repositories and services for the business logic, Entity Framework Core for data access.
- Keep plan generation rules-based. Do not add AI to it.
- Each user's data must stay isolated. A user can only read and change their own records.
- Never commit secrets, keys or connection strings. Use environment variables or GitHub Actions secrets.
- Ask the maintainer before changing the database schema or the deployment setup.
- Record each new architectural decision in `docs/decisions/`, in the same pull request, and add it to the index there. Take the reasons from issues, pull requests and the maintainer; where none is recorded, ask, and mark it open.
- Keep the full test run under 5 minutes. If it goes over, report it and suggest raising the budget by 30 or 60 seconds. The maintainer decides.

## Before opening a pull request
The .NET 10 SDK may not be on `PATH`. If `dotnet` is missing, try `export PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet"`.

```bash
dotnet format WorkoutTracker.slnx --verify-no-changes
dotnet build WorkoutTracker.slnx -c Release
dotnet test WorkoutTracker.slnx -c Release
```

Run `deploy/smoke-test.sh` too when a change touches the build, the Dockerfile, startup or the database. CI runs all of these on every pull request.

## Keep `docs/what-we-test.md` current
`docs/what-we-test.md` explains in plain English, for product managers, what the tests check. **Any pull request that adds, changes, removes, skips or un-skips a test updates that page in the same pull request.** That includes turning on steps of the journey test. Write it for a non-programmer: describe what a user would notice, not class or method names. Update the "Last updated" line too.

## Where things are
- `src/WorkoutTracker.Shared`: models, DTOs and the unit conversion helper. Weights are stored in pounds and distances in miles; only what is shown is converted.
- `src/WorkoutTracker.Api`: controllers, services, repositories, EF Core (`Data/`), and the plan rules.
- `src/WorkoutTracker.Web`: the Blazor WebAssembly front end, served by the API.
- `tests/`: unit, integration (`TestAppFactory` gives each test class its own SQLite file) and browser tests.
- `deploy/`: Dockerfile, local Docker Compose file and the smoke test.
