# 0002. SQLite with Entity Framework Core on one machine

**Status:** Accepted.

## Context

The app needs to store accounts, plans, logged sets and sign-in keys.

## Decision

- SQLite, in a single file on a mounted volume.
- Entity Framework Core for data access, with migrations applied when the app starts ([#11](https://github.com/githubacct54385/workout-tracker/pull/11)).
- Exactly one machine runs the app ([Fly.io setup](../fly-io-setup.md)).
- IDs are GUIDs, so records made offline on different devices don't clash ([#4](https://github.com/githubacct54385/workout-tracker/issues/4)).
- Timestamps are stored as UTC ticks, so SQLite can sort and filter by time ([#11](https://github.com/githubacct54385/workout-tracker/pull/11)).

**Who chose:** SQLite was set in the first README ([#1](https://github.com/githubacct54385/workout-tracker/pull/1)). Entity Framework Core is the maintainer's rule ([CLAUDE.md](../../CLAUDE.md)). Schema changes need the maintainer's approval.

## Other options

None recorded.

## Why

- **Entity Framework Core:** it is the standard .NET convention, which the maintainer asked for.
- **One machine:** this follows from SQLite, which only one machine can use here.
- **SQLite:** the maintainer wanted a simple database that ships alongside the application, which isn't a large one.
- **Docker:** they also wanted to practice running the application and its database together with Docker.

## Downsides

- The app can't run on a second machine, so there is no failover, and a deploy restarts the only copy.
- The database lives on one volume. Backups ([0008](0008-litestream-backups-to-r2.md)) cover losing it.
- Opening the file from outside the container while the app runs corrupted it in testing ([#13](https://github.com/githubacct54385/workout-tracker/pull/13)).
- Some schema changes need hand-written SQL, as one did in [#42](https://github.com/githubacct54385/workout-tracker/pull/42).
