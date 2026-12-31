# CODE-REVIEW-D991 — [High] Close during start loses session

**Item:** CODE-REVIEW-D991 — [High] Close during start loses session
**Branch:** `review/code-review-d991-close-during-start`
**Run:** feature/2026-12-31-packages-review-release

## Summary

Until the start has gone through, the session on the disk is the whole one and the window shows part of it. Nothing writes over it before that.

- `EditorLifecycle` remembers whether the session is back. Until then `KeepSessionOnClose` and `SaveSession` answer `false` without writing, and the close asks about unsaved changes.
- `EditorLifecycle.Started` completes when the start is over; `OpenForwardedAsync` waits for it.
- `WorkspaceSession.RestoreAsync` answers `null` when the window already had a tab. When the session it left out holds unsaved text, the session is not written for this run and the status line says it comes back at the next start.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Desktop/Services/EditorLifecycle.cs`
  - `src/Enigma.TextEditor.Desktop/Services/WorkspaceSession.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/MainWindowViewModel.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/CrashRecoveryTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/ExplorerSessionTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/ForwardedFilesTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/HotExitTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/SessionRestoreTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/SessionStartupTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/FileExplorerViewTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-D991.md`
- Created:
  - `docs/done/CODE-REVIEW-D991.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Whether an editor that was never started may write | It may not | The start is posted after the window is shown, so a close can come before it |
| What to do when a file was opened before the session was back | Keep the file, leave the session on the disk and write none in this run | The rule that what the user opened wins stays; the texts only the disk has are not given up for it |
| A session without unsaved text in that case | Replaced, as before | Only tabs and splits are lost, which is what the existing rule accepts |

## Deviations & follow-ups

- **Wider than the plan:** the plan named the close only. Reading the restore showed the same loss when a file was opened, or handed over by another launch, while the session was being read. Opening several files at once from a file manager could do it.
- Fix cycles used: 2, both on the tests: twelve of them closed an editor they had never started. They now start it, after opening their files. of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3647 tests, 3643 passed, 0 failed, 4 skipped. Failures: none.
- Added, 4 tests: a close while the session comes back, a start that failed, a file opened first (all in `SessionStartupTests`), files handed over during the start (`ForwardedFilesTests`).
