# FEATURE-594A-PHASE04 — Watch the open files

**Item:** FEATURE-594A — Follow files changed on disk
**Branch:** `feature/feature-594a-phase04-disk-watcher`
**Run:** feature/2026-12-24-feature-594a

## Summary

The feature is on: a file another program writes is shown as it now is, within half a second.

`DiskChangeWatcher` looks at every open text file each 500 ms, by path. A file whose stamp changed is read away from
the UI thread, in the buffer's own encoding, and only the run that differs goes into the buffer. `EditorLifecycle`
starts it once the start has gone through, and stops it when the window closes.

- **Unsaved changes** are never replaced. The buffer is marked, the status line says so once, and the file is taken as
  soon as the buffer is clean again.
- **A deleted file** leaves its buffer as it is, and is followed again if it comes back.
- **A file that cannot be read** (locked, past 32 MB) is reported once on the status line and in the log, and tried
  again when it next changes.
- **Hex tabs and untitled buffers** are left alone.

## Files/modules touched

- Created:
  - `src/Enigma.TextEditor.Desktop/Services/DiskChangeWatcher.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Services/DiskChangeWatcherTests.cs`
  - `docs/done/FEATURE-594A-PHASE04.md`
- Modified:
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs`
  - `src/Enigma.TextEditor.Desktop/Services/EditorLifecycle.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/DocumentViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/Extensions/ServiceCollectionExtensions.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Infrastructure/EditorHarness.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/CompositionRootTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/DiskRefreshViewTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-594A.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A tick during the editor's own save | `DocumentViewModel.IsBeingWritten`, a count `DocumentService` keeps round the write: such a file is not looked at, and a look that began before is dropped | Between the write and `MarkSaved` the save looked like another program's change: a false message, or a half-written file loaded into a clean buffer with its undo history lost |
| A look overtaken by a save or a reopen | Dropped when the buffer's `DiskStamp` is no longer the one the look began with | The same race, from the other side |
| When a result is applied | Always on a later turn of the UI thread (`ForceYielding`) | A buffer never changes inside the call that asked, however fast the disk; the tests of the races are then certain, not likely |
| Closed buffers | Only the failed stamps are pruned; a look in flight removes itself when it ends | Its own task holds the buffer anyway |

## Deviations & follow-ups

- **Deviation from the plan:** the two guards against the editor's own save, above. The plan's acceptance criterion,
  "the editor's own save causes no refresh", did not hold in that window without them.
- **Follow-up (Windows):** a file locked outright, written, then released without its size or time moving again stays
  as it was in the tab until its next change. That is the plan's rule (*tried again at the next change*).
- **Follow-up:** a program that saves by emptying the file and writing it again can be caught in between. The tab then
  shows the empty file until the next look, and a caret in the middle is lost.
- **To check by hand:** the two manual checks of the plan, on Linux and on Windows.
- Pre-existing failures: see `docs/done/FEATURE-594A-PHASE01.md`.

## Documentation sweep

- Checked, nothing made untrue: `README.md` (its *Refresh* is the explorer's, which is unchanged), `RELEASENOTES.md`,
  `docs/RELEASE.md`, the key bindings help. The new behaviour is for the next release item to describe, as planned.

## Build/test evidence

- Baseline: see `docs/done/FEATURE-594A-PHASE01.md`.
- `dotnet build Enigma.TextEditor.slnx`: 0 warnings, 0 errors.
- Whole suite: 3623 tests, 3617 passed, 2 failed (the baseline's), 4 skipped.
- Tests added (22): `DiskChangeWatcherTests` (20), `DiskRefreshViewTests` (1), `CompositionRootTests` (1).
- `DiskChangeWatcherTests` run 40 times, 8 at once: no failure.
- Tried on the real clock, with the real window (headless) and a writer adding a line every 20 ms with the file held
  open: after `G` the view stayed at the end at every sample. After `Vkkk` the selection, the caret and the view did not
  move while the file grew by more than 120 lines, and the text ended equal to the file. A throw-away test, not kept.
- Fix cycles used: 0 of 3.
