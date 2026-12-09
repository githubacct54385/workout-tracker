# Setting up Fly.io for the staging site

This guide covers the one-time setup the maintainer does on [Fly.io](https://fly.io) before the app can be deployed there: the account, the app, the storage volume for the database, and the deploy token for GitHub Actions.

These steps are done by hand, by the maintainer. Coding agents never create Fly.io accounts and never see the deploy token. Once the steps are done, a separate pull request adds `deploy/fly.toml` and the deploy workflow (see [What happens next](#what-happens-next)).

It takes about 15 minutes.

## What you'll end up with

| Thing | Example | Secret? |
|---|---|---|
| A Fly.io account with a payment method | | |
| An app name | `workout-tracker-staging` | No |
| A region close to you | `iad` (Ashburn, Virginia) | No |
| A 1 GB volume called `data` for the SQLite database | | No |
| A deploy token, saved as the GitHub secret `FLY_API_TOKEN` | | **Yes** |

## 1. Create the account

1. Go to <https://fly.io/app/sign-up> and sign up. Signing up with GitHub is simplest.
2. Add a credit card under **Billing**. Fly.io asks for one before you can create apps. A single small app with a 1 GB volume should cost a few dollars a month at most; check <https://fly.io/docs/about/pricing/> for current prices.
3. Optional: in **Billing**, turn on email alerts so you hear about unexpected charges.

## 2. Install the `fly` command-line tool

On macOS with Homebrew:

```bash
brew install flyctl
```

Without Homebrew (macOS or Linux):

```bash
curl -L https://fly.io/install.sh | sh
```

Check it works:

```bash
fly version
```

## 3. Sign in

```bash
fly auth login
```

This opens the browser. Sign in, then come back to the terminal.

## 4. Pick an app name and a region

- **App name:** it becomes the site's address, `https://<app-name>.fly.dev`, and must be unique across all of Fly.io. Use lowercase letters, numbers and dashes, for example `workout-tracker-staging`. If it's taken, add something, such as `workout-tracker-staging-ab`.
- **Region:** pick the one closest to you. To list them:

```bash
fly platform regions
```

Examples: `iad` (Virginia), `ord` (Chicago), `sjc` (San Jose), `lhr` (London), `fra` (Frankfurt), `syd` (Sydney).

## 5. Create the app

This only reserves the name. Nothing is deployed yet.

```bash
fly apps create workout-tracker-staging
```

Replace `workout-tracker-staging` with your app name in this and every later command. If you're asked for an organization, pick your personal one.

## 6. Create the volume for the database

The app keeps its SQLite database in `/data` inside the container (see `deploy/Dockerfile`). On Fly.io, `/data` must be a volume, or the database is wiped on every deploy.

```bash
fly volumes create data --app workout-tracker-staging --region iad --size 1
```

- Use the region you picked in step 4. The volume and the app must be in the same region.
- The name must be `data`; the config file in the next pull request mounts the volume by that name.
- Fly.io warns that a single volume has no copy on another machine, and asks whether to continue. Answer **yes**. SQLite can only run on one machine, so this app always runs as one machine with one volume.
- Fly.io takes a daily snapshot of the volume, so a staging database can be restored if something goes wrong. To see them: `fly volumes list --app workout-tracker-staging`, then `fly volumes snapshots list <volume-id>`.

## 7. Create the deploy token and save it in GitHub

GitHub Actions needs a token to deploy. A **deploy token** can only deploy this one app, which is safer than your personal login.

1. Create the token, valid for one year:

   ```bash
   fly tokens create deploy --app workout-tracker-staging --expiry 8760h
   ```

   It prints a long value starting with `FlyV1`. Treat it like a password.

2. Save it as a GitHub Actions secret named `FLY_API_TOKEN`:
   - On GitHub, open the repository, then **Settings** → **Secrets and variables** → **Actions** → **New repository secret**.
   - Name: `FLY_API_TOKEN`. Secret: paste the whole token. Click **Add secret**.

   Or, with the GitHub CLI, which prompts for the value so it never appears in your shell history:

   ```bash
   gh secret set FLY_API_TOKEN --repo githubacct54385/workout-tracker
   ```

3. Clear the token from your terminal (close the window or run `clear`). Don't save it in a file, commit it, or paste it into a chat with Claude or anyone else.

If the token ever leaks, revoke it: `fly tokens list --app workout-tracker-staging` shows its ID, and `fly tokens revoke <id>` cancels it. Then create a new one and update the GitHub secret.

## 8. Check everything

```bash
fly apps list
fly volumes list --app workout-tracker-staging
gh secret list --repo githubacct54385/workout-tracker
```

You should see the app (status "pending" until the first deploy is normal), one volume called `data` in your region, and `FLY_API_TOKEN` in the list of secrets. GitHub shows only the name, never the value.

## What happens next

The app is `workout-tracker-staging` in region `lax`. The repository has:

- `deploy/fly.toml`: the app name and region, port 8080, the `data` volume mounted at `/data`, the database setting `ConnectionStrings__Default=Data Source=/data/workouttracker.db`, one machine that stops when idle, a health check on `/api/health`, and `Registration__Open = "false"`, which closes sign-ups (existing accounts still log in; set it to `"true"` to let someone new sign up).
- `.github/workflows/deploy-staging.yml`: deploys `master` to Fly.io with `FLY_API_TOKEN` after CI passes on it, and checks the site reports healthy. You can also start it by hand: **Actions** → **Deploy to staging** → **Run workflow**.

Sign-in keys are stored in the database, on the volume, so they need no secret. Database backups need four secrets: see [Database backups](backups.md).

## Removing it

To delete the staging site, its volume, and all its data, which can't be undone:

```bash
fly apps destroy workout-tracker-staging
```

Then delete the `FLY_API_TOKEN` secret in GitHub.
