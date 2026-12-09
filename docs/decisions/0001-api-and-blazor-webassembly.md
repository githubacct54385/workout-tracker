# 0001. ASP.NET Core API serving an installable Blazor WebAssembly app

**Status:** Accepted.

## Context

The app is used to follow and log a workout, and the planned features include installing it on a phone and logging sets offline ([README](../../README.md)).

## Decision

- An ASP.NET Core API on .NET 10 holds the data and the rules.
- The front end is Blazor WebAssembly with a service worker and a manifest, so it can be installed as a Progressive Web App.
- The API serves the front end, so both come from one address and one container ([#3](https://github.com/githubacct54385/workout-tracker/issues/3)).
- Models and request shapes live in a shared project that both sides use ([#4](https://github.com/githubacct54385/workout-tracker/issues/4)).

**Who chose:** the stack was set in the first README ([#1](https://github.com/githubacct54385/workout-tracker/pull/1)) and the project skeleton ([#2](https://github.com/githubacct54385/workout-tracker/issues/2)).

## Other options

None recorded.

## Why

In the maintainer's words, put briefly:

- Most of their experience is in C#, and they find it easier to read and understand than JavaScript or TypeScript, which they also know.
- They want to work as, and present themselves as, a C# and Blazor developer.

## Downsides

- A first visit downloads the .NET runtime and the app (about 2.7 MB was measured on staging in [#67](https://github.com/githubacct54385/workout-tracker/pull/67)).
- The app needs a loading screen while it starts and checks who is signed in ([#67](https://github.com/githubacct54385/workout-tracker/pull/67)).
- Installed copies get a new version only after the service worker has updated and the app has been fully closed.
- The front end and the API are deployed together; neither can be released alone.
