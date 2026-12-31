# CODE-REVIEW-65AC — [High] Restored text overwrites a file

**Item:** CODE-REVIEW-65AC — [High] Restored text overwrites a file
**Branch:** `review/code-review-65ac-restored-text-stamp`
**Run:** feature/2026-12-31-packages-review-release

## Summary

The editor compares a file's stamp before it saves over it, but the session did not keep the stamp: after a restart, the first save of restored text replaced another program's version silently.

- `SessionDocument.DiskStamp`, optional, written for a buffer whose text is kept. The format stays at version 2: 1.25 ignores the field, and 1.26 reads a session without it.
- `DocumentService.RestoreUnsaved` gives it to the buffer. The disk watcher then marks the tab too.
- `MayOverwriteAsync` asks when the stamp is unknown and the file is there. This also covers `:e new.txt` when the file appeared since, left open by CODE-REVIEW-B828.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Documents/DocumentContent.cs`
  - `src/Enigma.TextEditor.Core/Sessions/SessionDocument.cs`
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/DocumentViewModel.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Sessions/SessionTextFilesTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Services/DocumentServiceTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/HotExitTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-65AC.md`
- Created:
  - `docs/done/CODE-REVIEW-65AC.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A session of 1.25, which has no stamp | The first save of its restored text asks once | Nothing says whether the file changed; one question is cheaper than a lost version |

## Deviations & follow-ups

- None.
- Fix cycles used: 1: `SavingTextTheSessionKept_AsksNothing` pinned the gap FEATURE-594A PHASE05 had recorded (kept text has no stamp, so no question). It now expects the question for a session without a stamp. of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3725 tests, 3721 passed, 0 failed, 4 skipped. Failures: none.
- Added: a file changed since the close, answered yes and no; a file not changed (`HotExitTests`); a file that appeared under a new name (`DocumentServiceTests`); the stamp read back to the tick (`SessionTextFilesTests`).
