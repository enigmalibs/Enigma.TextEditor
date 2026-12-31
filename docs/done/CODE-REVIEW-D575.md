# CODE-REVIEW-D575 — [Low] Instance server runs outside host

**Item:** CODE-REVIEW-D575 — [Low] Instance server runs outside host
**Branch:** `review/code-review-d575-hosted-instance-server`
**Run:** feature/2026-12-31-packages-review-release

## Summary

The composition root started `RunningInstance` by hand and disposed it in `OnExit`. `RunningInstanceService`, an `IHostedService`, now owns it: `host.StopAsync` stops it before anything is disposed. The window says where files go with `HandFilesTo`; until then a launch opens its files itself, as when it could not reach the pipe.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Desktop/App.axaml.cs`
  - `src/Enigma.TextEditor.Desktop/Extensions/ServiceCollectionExtensions.cs`
  - `src/Enigma.TextEditor.Desktop/Services/RunningInstance.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/CompositionRootTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-D575.md`
- Created:
  - `src/Enigma.TextEditor.Desktop/Services/RunningInstanceService.cs`
  - `docs/done/CODE-REVIEW-D575.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| `RunningInstance` itself as the hosted service, or a class around it | A class around it | It keeps its own tests, and the host's part stays small |

## Deviations & follow-ups

- None.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3771 tests, 3767 passed, 0 failed, 4 skipped. Failures: none.
- Added: a started host names this instance, refuses files until a window takes them, hands them over after, and removes the pointer when it stops.
- The application itself, with settings of its own: a second launch handed its file over and ended with exit code 0, and `SIGTERM` then ended the first one in order, with both files in the session.
