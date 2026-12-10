# 0006. Fly.io staging that sleeps when idle, deployed by GitHub Actions

**Status:** Accepted.

## Context

The app needs a site the maintainer can use from a phone, with a disk that keeps the database between deploys.

## Decision

- One Docker container on one Fly.io machine in `lax`, with a volume for the database ([`fly.toml`](../../deploy/fly.toml)).
- The machine stops when idle and starts on the next visit.
- Every merge to `master` deploys once CI passes; it can also be started by hand ([#46](https://github.com/githubacct54385/workout-tracker/pull/46)).
- The maintainer creates the account and the deploy token; coding agents never see the token.

**Who chose:** the maintainer asked for the deploy, picked the region and chose to deploy on every merge. Stopping when idle was a coding agent's proposal, accepted by the maintainer ([#46](https://github.com/githubacct54385/workout-tracker/pull/46)).

## Other options

- Keeping one machine always running, which costs more ([#46](https://github.com/githubacct54385/workout-tracker/pull/46), [#67](https://github.com/githubacct54385/workout-tracker/pull/67)).
- Deploying only by hand ([#46](https://github.com/githubacct54385/workout-tracker/pull/46)).

No other hosting service is recorded as considered.

## Why

- **Sleeping when idle:** it keeps the cost down for a staging site.
- **Fly.io:** the maintainer knows Azure and had recently used Supabase and Cloudflare, and wanted to try something new. They asked for hosting that runs .NET 10 in Docker containers, and Fly.io was recommended.

## Downsides

- The first visit after a quiet spell waits for the machine to start: 6.2 seconds was measured in [#67](https://github.com/githubacct54385/workout-tracker/pull/67).
- Regular health pings would keep it awake, which blocks uptime checks ([0010](0010-error-alerts-with-sentry.md)).
- A merge reaches staging with no separate approval step; the pull request review and CI are the gate.
- There was no production site; [0011](0011-production-site.md) adds one.
