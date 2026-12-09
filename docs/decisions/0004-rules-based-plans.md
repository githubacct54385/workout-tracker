# 0004. Rules-based plan generation, with no AI

**Status:** Accepted.

## Context

Each user gets a weekly plan built from the exercise library and their choices: goal, training days, equipment and workout length.

## Decision

- Fixed rules build the plan. No AI model is used, for plans, swaps or weight suggestions.
- The same inputs and seed give the same plan, with no hidden randomness ([#17](https://github.com/githubacct54385/workout-tracker/issues/17)).
- The generator has no database or HTTP dependencies.
- The rules are written out in the [README](../../README.md#plan-rules).

**Who chose:** the maintainer ([CLAUDE.md](../../CLAUDE.md)). The sets, reps and split were proposed by a coding agent and accepted by the maintainer in [#17](https://github.com/githubacct54385/workout-tracker/issues/17).

## Other options

None recorded.

## Why

Cost. AI APIs charge per use, and the app is free for the maintainer and their friends, so costs should stay as close to zero as possible. The maintainer would be more comfortable using AI if the site had paid subscriptions.

## Downsides

- Plans only know what the rules say. They don't adapt to injuries, preferences or free-text requests.
- Every new behavior needs code and tests.
- Variety is limited by the library: when someone's equipment offers one exercise for a muscle, it repeats ([#40](https://github.com/githubacct54385/workout-tracker/pull/40)).
