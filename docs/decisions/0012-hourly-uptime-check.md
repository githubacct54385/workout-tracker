# 0012. An hourly uptime check from GitHub Actions

**Status:** Proposed. The maintainer has to choose the service and the cost ([#94](https://github.com/githubacct54385/workout-tracker/issues/94)).

## Context

The maintainer wants to hear when the production site is unreachable ([#94](https://github.com/githubacct54385/workout-tracker/issues/94)). The production machine stops when idle ([0011](0011-production-site.md)), and every check wakes it, so frequent checks would keep it running and cost more.

## Decision

- A scheduled GitHub Actions workflow asks production for `/api/health` once an hour ([`uptime-check.yml`](../../.github/workflows/uptime-check.yml)).
- It allows 2 minutes, for the machine to start. If the site isn't healthy by then, the run fails and GitHub emails the maintainer.
- Staging is not checked.

**Who chose:** a coding agent proposed it; waiting for the maintainer.

## Other options

- A Sentry uptime monitor, which can check hourly, next to the error alerts ([0010](0010-error-alerts-with-sentry.md)).
- A check every few minutes from an uptime service, which would keep the machine awake.

## Why

- **Hourly:** the machine sleeps most of the hour, so the check costs a few cents a month.
- **GitHub Actions:** free for this public repository, kept in the repository, and needs no new account or key.
- Other reasons: **Open**.

## Downsides

- A site that goes down can take up to an hour to be noticed, and GitHub sometimes runs scheduled workflows late.
- GitHub turns scheduled workflows off after 60 days with no commits, after an email warning.
- The failure email goes to whoever last changed the schedule in the workflow file.
