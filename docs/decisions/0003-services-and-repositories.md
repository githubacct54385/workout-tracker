# 0003. Services and repositories for business logic

**Status:** Accepted.

## Context

Controllers need somewhere to put rules and database queries.

## Decision

- Controllers handle HTTP and call a service.
- Services hold the business logic.
- Repositories hold the Entity Framework Core queries, and each query for a user's data takes the owner's ID ([#13](https://github.com/githubacct54385/workout-tracker/pull/13)).
- Pure rules, such as plan generation and streaks, are classes with no database or HTTP, so unit tests can call them directly ([#17](https://github.com/githubacct54385/workout-tracker/issues/17)).
- The API returns shared DTOs rather than database entities ([#29](https://github.com/githubacct54385/workout-tracker/pull/29)).

**Who chose:** the maintainer ([CLAUDE.md](../../CLAUDE.md)).

## Other options

None recorded.

## Why

The maintainer asked for standard .NET conventions: repositories and services for the business logic, Entity Framework Core for data access.

## Downsides

- A simple endpoint passes through three layers.
- There is an extra layer over Entity Framework Core, which already does much of what a repository does.
- The pattern is not followed everywhere: `AccountService` and `ExportService` use `AppDbContext` directly.
