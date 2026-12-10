# Architecture decisions

One short record for each decision that shapes this project: the context, what was decided, the other options, why, and what it costs.

| # | Decision | Reason |
|---|---|---|
| [0001](0001-api-and-blazor-webassembly.md) | ASP.NET Core API serving an installable Blazor WebAssembly app | Recorded |
| [0002](0002-sqlite-and-ef-core.md) | SQLite with Entity Framework Core on one machine | Recorded |
| [0003](0003-services-and-repositories.md) | Services and repositories for business logic | Recorded |
| [0004](0004-rules-based-plans.md) | Rules-based plan generation, with no AI | Recorded |
| [0005](0005-cookie-sign-in-and-data-isolation.md) | Cookie sign-in with ASP.NET Core Identity, and per-user data | Recorded |
| [0006](0006-fly-io-staging.md) | Fly.io staging that sleeps when idle, deployed by GitHub Actions | Recorded |
| [0007](0007-offline-logging-and-sync.md) | Offline logging and sync | Recorded |
| [0008](0008-litestream-backups-to-r2.md) | Database backups with Litestream to Cloudflare R2 | Recorded |
| [0009](0009-test-layers-and-time-budget.md) | Three test layers and a 5-minute budget | Recorded |
| [0010](0010-error-alerts-with-sentry.md) | Server error alerts with Sentry | Recorded |
| [0011](0011-production-site.md) | A separate production site, deployed only with the maintainer's approval | Partly recorded |
| [0012](0012-hourly-uptime-check.md) | An hourly uptime check from GitHub Actions | Partly recorded |

## How to read them

- **Reasons** come from issues, pull requests, docs and the maintainer. Where none was recorded, the record says **Open** instead of guessing.
- **Who chose** says whether the maintainer set the rule, or a coding agent recommended it and the maintainer accepted it.
- **Other options** lists only options that were actually recorded as considered.
- **Downsides** are what follows from the design as built.

## Adding a record

A pull request that makes a new architectural decision adds its record here, with the next number, and a line in the table. When a decision is replaced, keep the old record and mark it "Replaced by" the new one.
