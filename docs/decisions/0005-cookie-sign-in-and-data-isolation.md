# 0005. Cookie sign-in with ASP.NET Core Identity, and per-user data

**Status:** Accepted.

## Context

Several people use one site, and each may only see their own records.

## Decision

- ASP.NET Core Identity with email and password ([#6](https://github.com/githubacct54385/workout-tracker/issues/6)).
- Sign-in is a cookie that is `HttpOnly`, `Secure` and `SameSite=Strict`, lasting 30 days and renewed while used ([#13](https://github.com/githubacct54385/workout-tracker/pull/13)).
- Passwords need at least 10 characters and no character mix. Five failures lock the account for 15 minutes.
- The keys that protect the cookie are stored in the database.
- The user's ID comes only from the cookie, never from the request, and repository queries filter by it.
- Records that belong to a user have a `UserId`, with a foreign key that deletes them with the account.
- Added later: a separate admin account with two-factor sign-in ([#85](https://github.com/githubacct54385/workout-tracker/pull/85)), invite codes while sign-ups are closed ([#86](https://github.com/githubacct54385/workout-tracker/pull/86)), and a per-visitor limit on sign-in attempts.

**Who chose:** data isolation is the maintainer's rule ([CLAUDE.md](../../CLAUDE.md)). The sign-in details were proposed by a coding agent and approved by the maintainer ([#13](https://github.com/githubacct54385/workout-tracker/pull/13)).

## Other options

Signing in with a social account was left out ([#6](https://github.com/githubacct54385/workout-tracker/issues/6)). No reason was recorded.

## Why

- **`HttpOnly` cookie:** page scripts can't read it.
- **Length rather than character mix:** it follows NIST guidance ([#13](https://github.com/githubacct54385/workout-tracker/pull/13)).
- **Keys in the database:** sign-ins survive restarts and redeploys.
- **Email and password:** this is a simple app, and ASP.NET Core Identity is safe enough when the usual standards are followed. The maintainer doesn't expect anyone to need Google or Apple sign-in here, though they might use it for another application.

## Downsides

- The app is responsible for passwords, lockouts and resets. Emailed resets need a mail server.
- There are no anti-forgery tokens; protection against cross-site requests rests on `SameSite=Strict`.
- Isolation depends on every query filtering by owner. There is no database-wide filter, so integration tests guard it.
- The database holds the sign-in keys, so backups must stay private.
