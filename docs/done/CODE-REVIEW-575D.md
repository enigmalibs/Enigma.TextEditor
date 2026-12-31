# CODE-REVIEW-575D — [Medium] Terminate signal is ignored

**Item:** CODE-REVIEW-575D — [Medium] Terminate signal is ignored
**Branch:** `review/code-review-575d-terminate-signal`
**Run:** feature/2026-12-31-packages-review-release

## Summary

The host takes `SIGTERM` and Ctrl+C and keeps them from ending the process, but nothing told the window: the editor ran on until the system killed it. `App.CloseWhenAskedToStop` follows `ApplicationStopping` and closes the main window on the UI thread, so the session is kept and its lock released in order. The registration is dropped at the start of the exit.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Desktop/App.axaml.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/CompositionRootTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-575D.md`
- Created:
  - `docs/done/CODE-REVIEW-575D.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| none beyond the plan | — | — |

## Deviations & follow-ups

- An instance that does not own the session still asks about unsaved changes on such a close, as on any other. If the user cancels it, the host has already announced its stop, and a second `SIGTERM` does nothing.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3752 tests, 3748 passed, 0 failed, 4 skipped. Failures: none.
- Added: a host asked to stop from another thread requests one exit, and none once the registration is dropped.
- The application itself, on Linux with settings of its own: after `SIGTERM` it ended in 0.1 s with exit code 0, `session.json` was written with the open file, and the log shows the ordinary shutdown.
