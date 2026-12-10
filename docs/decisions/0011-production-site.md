# 0011. A separate production site, deployed only with the maintainer's approval

**Status:** Accepted.

## Context

Friends should use a site that is separate from staging, where changes are tried first. It has to exist before friends are invited, because an app installed from staging would have to be installed again from production ([#114](https://github.com/githubacct54385/workout-tracker/issues/114)).

## Decision

- A second Fly.io app in `lax`, with its own volume and database ([`fly.production.toml`](../../deploy/fly.production.toml)).
- The app is `workout-tracker`, at https://workout-tracker.fly.dev. The name is set once, as the GitHub Actions variable `FLY_PRODUCTION_APP`, not in the repository.
- The staging accounts and workouts are copied to production once, at setup, because the workouts logged on staging are real.
- Staging still deploys on every merge to `master`. Production deploys only when the maintainer starts the workflow and approves it in the `production` environment, and only a `master` commit that passed CI ([`deploy-production.yml`](../../.github/workflows/deploy-production.yml)).
- Production has its own deploy token, kept as an environment secret.
- Backups go to a separate R2 bucket. Two sites never write to the same bucket path.
- Error alerts go to the same Sentry project, with the environment `production`.
- The machine keeps running.
- It starts on the free `fly.dev` address. Sign-up is by invite code only.

**Who chose:** a coding agent suggested the plan in [#114](https://github.com/githubacct54385/workout-tracker/issues/114), and the maintainer asked for it to be built. The maintainer chose the app name and to copy the staging data.

## Other options

None recorded.

## Why

- **Separate from staging:** changes are tried on staging before friends see them.
- **Approval before deploy:** a merge alone shouldn't change the site friends use.
- **Always running:** friends don't wait for the machine to start, and an uptime check can ping it without changing anything ([#94](https://github.com/githubacct54385/workout-tracker/issues/94)).
- **Separate bucket and token:** a mistake or a leaked token on one site can't touch the other.
- **Copying staging data:** the maintainer wants to keep the workouts already logged there.
- Other reasons: **Open**.

## Downsides

- The always-running machine costs about $4 a month or a bit more, plus a little for storage.
- Deploying to production is a manual step, so it can fall behind staging.
