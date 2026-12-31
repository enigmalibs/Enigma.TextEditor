# CODE-REVIEW-5594 — [Low] Raw exception messages shown

**Item:** CODE-REVIEW-5594 — [Low] Raw exception messages shown
**Branch:** `review/code-review-5594-failure-wording`
**Run:** feature/2026-12-31-packages-review-release

## Summary

The framework's sentences repeated the whole path and named no way out, and a save refused because another program holds the file did not get the explanation a read got.

- `FileFailure.Describe` (new) takes over `DocumentService.Describe` and its lock test.
- A failure of the settings is described by its cause, not by the wrapper of the configuration library.
- A failed *Copy Path* says that the clipboard is not available.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Desktop/Services/DiskChangeWatcher.cs`
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs`
  - `src/Enigma.TextEditor.Desktop/Services/SettingsWriter.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/EditorTabViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/FileExplorerViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/WorkspaceViewModel.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Services/DocumentServiceTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/FileExplorerDeleteTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-5594.md`
- Created:
  - `src/Enigma.TextEditor.Desktop/Services/FileFailure.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Services/FileFailureTests.cs`
  - `docs/done/CODE-REVIEW-5594.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the clipboard's failure goes | A sentence of its own in `WorkspaceViewModel` | It is not a file's failure |
| Which Unix errors count as a full disk | `ENOSPC` and an exceeded quota | Both have the same way out |

## Deviations & follow-ups

- The sentence for a locked file is reached on Windows only. Its tests are skipped here and have to run there once.
- Fix cycles used: 1: a test of the trash pinned the bare framework message; it now starts with the entry's name. of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3762 tests, 3758 passed, 0 failed, 4 skipped. Failures: none.
- Added: `FileFailureTests`, one case per kind of failure and the unknown one. The error numbers of a full disk, a long name, a denied and a missing file were read from real failures on Linux.
