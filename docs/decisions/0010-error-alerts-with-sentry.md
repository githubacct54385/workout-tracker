# 0010. Server error alerts with Sentry

**Status:** Accepted. Uptime checks are deferred.

## Context

Nothing told the maintainer when the app errored or went down. Reports must not include passwords, tokens or other personal data ([#94](https://github.com/githubacct54385/workout-tracker/issues/94)).

## Decision

- Unhandled and logged server errors go to Sentry, which emails the maintainer.
- A report keeps the kind of error, where in the code it happened, and the request's method and address. Error messages, logged values, query strings, cookies, headers, request bodies and user details are removed. Performance tracing and breadcrumbs are off.
- Alerts are off until the `Sentry__Dsn` secret is set ([error alerts](../error-alerts.md), [#109](https://github.com/githubacct54385/workout-tracker/pull/109)).
- Uptime checks wait.

**Who chose:** Sentry was a coding agent's recommendation that the maintainer accepted.

## Other options

None recorded.

## Why

- **Sentry:** it has a free plan and needs only one account.
- **Removing messages and values:** either can quote an email address or something a user typed.
- **No uptime checks yet:** frequent pings would keep the sleeping staging machine awake ([0006](0006-fly-io-staging.md)).

## Downsides

- Reports leave out the error message, so finding the cause often means reading `fly logs`.
- A site that is down sends no alert.
- Errors that happen only in the browser are not reported.
- Another company receives data about errors.
