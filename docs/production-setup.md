# Setting up the production site

Friends use the production site. Staging stays where changes are tried first. This guide lists the one-time steps the maintainer does by hand. Coding agents never create accounts and never see tokens, keys or the Sentry DSN.

The plan is issue [#114](https://github.com/githubacct54385/workout-tracker/issues/114); the decision record is [0011](decisions/0011-production-site.md).

## How production differs from staging

| | Staging | Production |
|---|---|---|
| Config | `deploy/fly.toml` | `deploy/fly.production.toml` |
| App name | `workout-tracker-staging` | the GitHub variable `FLY_PRODUCTION_APP` |
| Deploys | every merge to `master` once CI passes | only when the maintainer starts and approves it |
| Deploy token | secret `FLY_API_TOKEN` | secret `FLY_PRODUCTION_API_TOKEN`, in the `production` environment |
| Backups | its own R2 bucket | its own, separate R2 bucket |
| Error alerts | Sentry, environment `staging` | the same Sentry project, environment `production` |
| Sign-up | invite code only | invite code only |

Region (`lax`), volume, health check, image and the machine stopping when idle are the same. The first visit after a quiet spell waits a few seconds for the machine to start.

## Before you start

The app name is `workout-tracker`, so the address is https://workout-tracker.fly.dev. Below, `<app>` stands for it. If `fly apps create` says the name is taken, pick another, use it everywhere instead, and update [0011](decisions/0011-production-site.md).

You need the `fly` and `gh` command-line tools, signed in (see [fly-io-setup.md](fly-io-setup.md), steps 2 and 3).

## 1. Create the app and its volume (Fly.io)

```bash
fly apps create <app>
fly volumes create data --app <app> --region lax --size 1
```

Answer **yes** to the warning about a single volume: SQLite runs on one machine only.

## 2. Tell GitHub the app name

```bash
gh variable set FLY_PRODUCTION_APP --repo githubacct54385/workout-tracker --body <app>
```

This is the only place the name is set. The deploy workflow reads it.

## 3. Create the `production` environment (GitHub)

1. On GitHub, open **Settings** → **Environments** → **New environment**, and name it `production`.
2. Tick **Required reviewers** and add yourself. Turn off **Allow administrators to bypass** if you want the approval even for yourself as admin.
3. Under **Deployment branches and tags**, choose **Selected branches and tags** and add `master`.

## 4. Create the deploy token and save it in the environment

```bash
fly tokens create deploy --app <app> --expiry 8760h
```

Save it as an **environment** secret, so only an approved deploy can read it:

```bash
gh secret set FLY_PRODUCTION_API_TOKEN --env production --repo githubacct54385/workout-tracker
```

Paste the token when asked, then clear your terminal. Never paste it into a chat.

## 5. Create the backup bucket (Cloudflare R2)

Follow [backups.md](backups.md), steps 1 and 2, with a **new** bucket, for example `workout-tracker-backups-production`, and a **new** API token limited to that bucket. Never point production at the staging bucket. Then:

```bash
 fly secrets set --stage --app <app> LITESTREAM_BUCKET=<bucket> LITESTREAM_ENDPOINT=https://<account-id>.r2.cloudflarestorage.com LITESTREAM_ACCESS_KEY_ID=<key-id> LITESTREAM_SECRET_ACCESS_KEY=<secret>
```

`--stage` saves them for the first deploy instead of restarting a machine that doesn't exist yet.

## 6. Turn on error alerts (Sentry)

Use the same Sentry project and DSN as staging:

```bash
 fly secrets set --stage --app <app> Sentry__Dsn=<dsn>
```

## 7. First deploy

On GitHub, open **Actions** → **Deploy to production** → **Run workflow** on `master`, then **Review deployments** → **Approve**. The workflow checks that CI passed on the commit, deploys, and waits for `/api/health` to report healthy.

## 8. Copy the staging data

The staging accounts and workouts come across once, after the first deploy. This copies the database straight from the staging machine, so it needs no Cloudflare keys. Log nothing on staging or production until it is done: the copy replaces production's database.

1. Open https://workout-tracker-staging.fly.dev so the staging machine is awake.
2. In a new, empty folder on your computer, download the database and its recent-changes file:

   ```bash
   fly ssh sftp get /data/workouttracker.db staging.db --app workout-tracker-staging
   fly ssh sftp get /data/workouttracker.db-wal staging.db-wal --app workout-tracker-staging
   ```

   If the second command says the file doesn't exist, that's fine.

3. Combine them into one clean file and check it. The second command should print `ok`.

   ```bash
   sqlite3 staging.db "VACUUM INTO 'export.db'"
   sqlite3 export.db "PRAGMA integrity_check"
   ```

4. Open `https://<app>.fly.dev` so the production machine is awake, then upload the file:

   ```bash
   fly ssh sftp put export.db /data/restored.db --app <app>
   ```

5. Open a shell on production, swap the files, keeping the old ones, and leave:

   ```bash
   fly ssh console --app <app>
   cd /data
   mkdir old
   mv workouttracker.db* old/
   mv restored.db workouttracker.db
   chown --reference=old/workouttracker.db workouttracker.db
   exit
   ```

6. Restart straight away:

   ```bash
   fly apps restart <app>
   ```

7. Open the site, sign in and check your workouts are there. Then delete the files in the folder on your computer (they hold account data), and the old copy on the machine:

   ```bash
   fly ssh console --app <app> -C "rm -rf /data/old"
   ```

This also copies the staging admin account and any unused invite codes. Workouts logged on staging after the copy stay on staging.

## 9. Check it works

1. Open `https://<app>.fly.dev`.
2. Logs show backups running: `fly logs --app <app>` has `replicating to` and no `level=ERROR`. The bucket has files under `database/`.
3. Send a test alert. It should reach Sentry tagged `production`, with an email:

   ```bash
   fly ssh console --app <app> --user app -C "dotnet /app/WorkoutTracker.Api.dll test-alert"
   ```

4. Try one restore on your computer from the **production** bucket, as in [backups.md](backups.md), "Try a restore on your computer", then delete the file.
5. Sign in with your staging admin account, which came across in step 8. Only if it didn't, create one:

   ```bash
   fly ssh console --app <app> --user app --pty -C "dotnet /app/WorkoutTracker.Api.dll create-admin admin@example.com"
   ```

6. Sign in as the admin and create an invite code for the first friend.

Optional: to send reset links by email, set the mail settings from [running-the-site.md](running-the-site.md#reset-a-forgotten-password) with `fly secrets set --app <app>`, with `Email__PublicUrl=https://<app>.fly.dev/`.

## Afterwards

- To deploy a change: merge it, check it on staging, then run **Deploy to production** and approve it.
- An hourly uptime check on `/api/health` emails you if the site is down ([error-alerts.md](error-alerts.md#uptime-check)). It runs only hourly so the machine can sleep in between.
- Backups run only while the machine is awake. That is when changes happen, so nothing is missed. Litestream's periodic full copies are also taken only while it is awake; the restore test in step 9 checks the copies work.
- The deploy token expires after a year. Create a new one as in step 4.
