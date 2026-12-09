# 0009. Three test layers and a 5-minute budget

**Status:** Accepted.

## Context

Coding agents write most changes, and every pull request is checked by CI before the maintainer reviews it.

## Decision

- **Unit tests** for pure logic, such as plan rules and streaks.
- **Integration tests** for anything that touches the database; each test class gets its own SQLite file ([#11](https://github.com/githubacct54385/workout-tracker/pull/11)).
- **Browser tests** with Playwright and headless Chromium for key flows ([#33](https://github.com/githubacct54385/workout-tracker/pull/33)).
- A **Docker smoke test** checks the built image from the outside ([#14](https://github.com/githubacct54385/workout-tracker/pull/14)).
- The full test run must finish within 5 minutes; CI fails the step if it doesn't. Only the maintainer raises the limit.
- [What we test](../what-we-test.md) describes the tests in plain English and is updated with them.

**Who chose:** the budget and the test notes are the maintainer's rules ([CLAUDE.md](../../CLAUDE.md)). The maintainer asked for CI ([#12](https://github.com/githubacct54385/workout-tracker/pull/12)) and the smoke test.

## Other options

None recorded.

## Why

- **Smoke test:** tests passed while the app loaded blank in the container, so the image itself has to be checked ([#14](https://github.com/githubacct54385/workout-tracker/pull/14)).
- **Real SQLite files:** each test class also runs the startup migrations on an empty database ([#11](https://github.com/githubacct54385/workout-tracker/pull/11)).
- **A test budget:** every change to the application should be tested, and a failure should keep the code off staging until the developer fixes it.
- **5 minutes:** it is a guide rather than a strict rule. When a run takes longer, the coding agent says so, and the maintainer decides whether to raise it, only for a real need such as more tests. No reason was given for the number itself.

## Downsides

- The smoke test runs as its own CI job, outside the 5-minute step.
- Browser tests need Chromium installed and only cover Chromium, not Safari on an iPhone.
- The budget will limit how many browser tests can be added.
