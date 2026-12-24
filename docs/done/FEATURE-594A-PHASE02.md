# FEATURE-594A-PHASE02 — Buffers take a disk change in place

**Item:** FEATURE-594A — Follow files changed on disk
**Branch:** `feature/feature-594a-phase02-buffer-disk-change`
**Run:** feature/2026-12-24-feature-594a

## Summary

A buffer now knows its file's stamp and can take the file's new text without replacing its own whole. Nothing calls
`ApplyDiskChange` in the application yet.

- **`DocumentViewModel.ApplyDiskChange(content, change)`** replaces only the run that differs, so anchors, carets and
  selections elsewhere stay where they are. It ends as a reload does: clean, with no undo history. A change that
  leaves the text as it is only takes the format and the stamp: no event, and the history is kept.
- **It refuses** a buffer with unsaved changes (`InvalidOperationException`) and a change outside the text.
- **`Refreshing` / `Refreshed`** are raised round the change, with it (`DiskRefreshEventArgs`), for the views.
- **`DiskStamp`** is the file as the buffer last read or wrote it: set on open, restore, reopen, refresh and save.
  `DocumentService` takes the stamp right after its own write, in the same background work.
- **`IsChangedOnDisk`** is there for the watcher (PHASE04); reading or writing the file clears it.

## Files/modules touched

- Created:
  - `src/Enigma.TextEditor.Desktop/ViewModels/DiskRefreshEventArgs.cs`
  - `docs/done/FEATURE-594A-PHASE02.md`
- Modified:
  - `src/Enigma.TextEditor.Desktop/ViewModels/DocumentViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/DocumentViewModelTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Services/DocumentServiceTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-594A.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| What `ApplyReload` and `ApplyDiskChange` share | Two private methods, `AdoptFile` (format, stamp, mark) and `ReplaceText` (replace, then start afresh) | The seven lines that make a buffer clean again must not drift apart |
| A negative removal length | Refused with the other changes outside the text | The plan's two conditions let it through to AvaloniaEdit |

## Deviations & follow-ups

- No deviation from the plan.
- Pre-existing failures: see `docs/done/FEATURE-594A-PHASE01.md`.

## Documentation sweep

- Checked, nothing made untrue: `README.md`, `RELEASENOTES.md`, `docs/RELEASE.md`. No user-facing change.

## Build/test evidence

- Baseline: see `docs/done/FEATURE-594A-PHASE01.md`.
- `dotnet build Enigma.TextEditor.slnx`: 0 warnings, 0 errors.
- Whole suite: 3583 tests, 3577 passed, 2 failed (the baseline's), 4 skipped.
- Tests added (13): `DocumentViewModelTests` (11), `DocumentServiceTests` (2).
- Fix cycles used: 0 of 3.
