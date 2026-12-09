# 0007. Offline logging and sync

**Status:** Accepted.

## Context

Logging a set should work without a connection ([#25](https://github.com/githubacct54385/workout-tracker/issues/25)).

## Decision

- A service worker caches the app's files. API answers are never cached by it.
- The browser's local storage keeps today's workout and the sets waiting to be sent, kept apart per user ([#56](https://github.com/githubacct54385/workout-tracker/pull/56)).
- Each set gets its ID on the device, so sending it twice does not duplicate it.
- `POST /api/sync/sets` takes a batch. For the same set, the latest save wins; a deleted set keeps its row so the deletion syncs too. A device clock that runs ahead is capped at the server's time. Sets up to 30 days old are accepted.
- A swap for today also works offline ([#78](https://github.com/githubacct54385/workout-tracker/pull/78)).

**Who chose:** [#25](https://github.com/githubacct54385/workout-tracker/issues/25) was drafted by a coding agent for the maintainer to edit; the design was accepted with [#56](https://github.com/githubacct54385/workout-tracker/pull/56).

## Other options

None recorded.

## Why

- **Offline logging:** people use the app on their phones in gyms with poor reception.
- **Latest save wins:** a simple rule for when one account is used on two devices. The maintainer doesn't think someone using two devices would mind the later save winning.

## Downsides

- When one set is changed on two devices, the older change is lost without a warning.
- Swaps differ: the one that reaches the server last wins, even if it was made earlier ([#78](https://github.com/githubacct54385/workout-tracker/pull/78)).
- Opening the app offline works only if it was opened online that same day.
- Waiting sets are sent only while Today is open.
- Cardio, plans and history need a connection.
- If the browser clears its storage, unsent sets are lost.
