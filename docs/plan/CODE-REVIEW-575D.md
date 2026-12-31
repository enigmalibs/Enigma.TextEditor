# CODE-REVIEW-575D — [Medium] Terminate signal is ignored

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-575d-terminate-signal`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **ASYNC-05** (Medium) of `docs/review/2026-12-31-solution.md`: the editor ignores a request to terminate.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Desktop/App.axaml.cs:57`
- **Consequence:** the host listens for `SIGTERM` and Ctrl+C, stops itself and keeps the signal from ending the process, but nothing tells the window. A logout, a system shutdown or `kill` leaves the editor running, half stopped, until the system kills it: the exit is delayed, the last seconds of typing are not kept, and the session lock is not released in order. Reproduced by starting the application, in 1.25.0 too.
- **Rule:** dotnet-solution-setup *Bootstrapping* (the host and the desktop lifetime end together).

## Steps

The fix: when the host is asked to stop, close the window on the UI thread, which keeps the session as any other close does.

1. Follow `IHostApplicationLifetime.ApplicationStopping` from the composition root, and close the main window through `IAppShutdown` on the UI thread.
2. Keep the ordinary exit, which stops the host itself, from asking for a second close.
3. Test the wiring; then start the application, send it `SIGTERM` and read its log.

## Acceptance criteria

- After `SIGTERM` the process ends by itself, and the session is kept.
- An ordinary close is unchanged.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Handling `SIGHUP` and `SIGKILL`.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
