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
- The machine stops when idle and starts on the next visit, like staging ([0006](0006-fly-io-staging.md)).
- It starts on the free `fly.dev` address. Sign-up is by invite code only.

**Who chose:** a coding agent suggested the plan in [#114](https://github.com/githubacct54385/workout-tracker/issues/114), and the maintainer asked for it to be built. The maintainer chose the app name, to copy the staging data, and to let the machine stop when idle instead of keeping it running.

## Other options

- Keeping the machine always running, about $4 a month or a bit more, so nobody waits for it to start and an uptime check can ping it often ([#114](https://github.com/githubacct54385/workout-tracker/issues/114)).

## Why

- **Separate from staging:** changes are tried on staging before friends see them.
- **Approval before deploy:** a merge alone shouldn't change the site friends use.
- **Stopping when idle:** the site is only for the maintainer and a few friends, so a few seconds' wait on the first visit is fine, and it costs less than keeping a machine running.
- **Separate bucket and token:** a mistake or a leaked token on one site can't touch the other.
- **Copying staging data:** the maintainer wants to keep the workouts already logged there.
- Other reasons: **Open**.

## Downsides

- The first visit after a quiet spell waits for the machine to start: 6.2 seconds was measured on staging ([#67](https://github.com/githubacct54385/workout-tracker/pull/67)).
- A frequent uptime check would keep the machine awake, so [#94](https://github.com/githubacct54385/workout-tracker/issues/94) needs another approach.
- Backups run only while the machine is awake. Changes only happen then, but Litestream's periodic full copies are also taken only then.
- Deploying to production is a manual step, so it can fall behind staging.
