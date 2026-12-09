# 0008. Database backups with Litestream to Cloudflare R2

**Status:** Accepted.

## Context

The only backups were Fly.io's daily volume snapshots. The database needed a copy off the volume, taken safely while the app runs, private, and expiring ([#91](https://github.com/githubacct54385/workout-tracker/issues/91)).

## Decision

- Litestream runs the app on the server and copies changes to a private Cloudflare R2 bucket, within about 10 seconds.
- Copies are kept for 30 days.
- A new or empty volume gets the latest copy back at startup. If the bucket can't be reached then, the app does not start.
- Credentials are Fly.io secrets. Without them, backups are off ([backups](../backups.md), [#105](https://github.com/githubacct54385/workout-tracker/pull/105)).

**Who chose:** a coding agent recommended Litestream and R2; the maintainer accepted and chose R2.

## Other options

Relying only on Fly.io's volume snapshots, which was the state before. No other tool or storage service is recorded as compared.

## Why

- **R2:** the maintainer already has a Cloudflare account and knows R2.
- **Separate from Fly.io:** the copies don't depend on the host that holds the database.
- **Litestream:** it meets the requirement to copy safely while the app is running.

## Downsides

- A second company holds account data and sign-in keys, so the bucket must stay private. The privacy notice names Cloudflare.
- Deleted data stays in backups for about 30 days.
- Changes made in the last seconds before a failure can be lost.
- If the database is present and the bucket can't be reached, the app keeps running and only logs errors, so backups can stop unnoticed.
- A point-in-time restore is done by hand.
