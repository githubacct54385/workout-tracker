# Server error alerts

When the server hits an error, it sends a report to [Sentry](https://sentry.io), which emails you. Alerts are **off** until the secret below is set.

A report holds the kind of error, where in the code it happened, and the request's method and address. Error messages, logged values, query strings, cookies, headers, form contents and user details are removed first (`src/WorkoutTracker.Api/Monitoring/ErrorReporting.cs`). For the full message, look at `fly logs`.

Not covered: errors that happen only in the browser. The site being unreachable is covered by the [uptime check](#uptime-check) below.

## Set up (maintainer)

1. Create a Sentry account on the free Developer plan, then a project for **ASP.NET Core**.
2. Copy the project's DSN (**Project Settings** → **Client Keys**). Skip Sentry's code changes: the app already has them.
3. Add it to Fly.io. This restarts the app. Type it in your own terminal; never commit it or paste it into a chat.

   ```bash
    fly secrets set --app workout-tracker-staging Sentry__Dsn=<dsn>
   ```

4. In the project's **Alerts**, check that a new issue sends you an email.
5. Once the app has deployed, send a test report:

   ```bash
   fly ssh console --app workout-tracker-staging --user app -C "dotnet /app/WorkoutTracker.Api.dll test-alert"
   ```

   It should appear in Sentry, with an email, within a few minutes. If the site is asleep, open it first.

## Turning alerts off

```bash
fly secrets unset Sentry__Dsn --app workout-tracker-staging
```

## Uptime check

Once an hour, GitHub Actions asks the production site for `/api/health` (`.github/workflows/uptime-check.yml`). If the site doesn't report healthy within 2 minutes, the run fails and GitHub emails you. It sends no data, only a request for the health page.

It runs hourly, not more often, because each check wakes the machine, which then stops again after a few idle minutes. That costs a few cents a month. A site that goes down can take up to an hour to be noticed.

- **Getting the email:** on GitHub, open your **Settings** → **Notifications** → **System** → **Actions**, and turn on email for failed workflows. GitHub sends a scheduled workflow's failures to the person who last changed its schedule.
- **Running it now:** **Actions** → **Uptime check** → **Run workflow**.
- **Pauses:** GitHub turns scheduled workflows off after 60 days with no commits to the repository, and emails a warning first. Turn it back on from the Actions tab.
- **Turning it off:** **Actions** → **Uptime check** → **⋯** → **Disable workflow**.
