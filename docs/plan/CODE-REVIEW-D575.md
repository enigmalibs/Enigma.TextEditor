# CODE-REVIEW-D575 — [Low] Instance server runs outside host

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-d575-hosted-instance-server`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **ASYNC-04** (Low) of `docs/review/2026-12-31-solution.md`: the instance server is started and stopped by hand outside the host.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Desktop/App.axaml.cs:93`
  - `src/Enigma.TextEditor.Desktop/App.axaml.cs:214`
- **Consequence:** carried over from the review of 2026-11-19 (ASYNC-02). It is stopped correctly today, but its place in the exit sequence is written by hand in `App.OnExit`.
- **Rule:** dotnet-async *General rules*; dotnet-solution-setup *Bootstrapping*.

## Steps

The fix: wrap it in an `IHostedService` registered with the shell, so that `host.StopAsync` stops it.

1. A hosted service that owns the `RunningInstance`; the window gives it what to do with files handed over.
2. `OnExit` loses its special case; the server still stops before the rest.
3. Tests: started and stopped with the host; files handed over reach the window.

## Acceptance criteria

- `App.OnExit` no longer names the instance server.
- A second launch still hands its files over, and the exit still stops the server first.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- The autosave, whose capture belongs to the UI thread.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
