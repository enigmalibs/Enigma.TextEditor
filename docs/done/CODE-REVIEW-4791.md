# CODE-REVIEW-4791 — [Medium] Long file names cannot be saved

**Item:** CODE-REVIEW-4791 — [Medium] Long file names cannot be saved
**Branch:** `review/code-review-4791-long-file-names`
**Run:** feature/2026-12-31-packages-review-release

## Summary

A save writes a temporary file beside the file, then moves it over. That file was named after the target plus 38 characters, so a name over 217 bytes went past the file system's 255 and every save failed. It is now `.<guid>.tmp`: 37 characters, still hidden, still in the same folder.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Documents/DocumentFile.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Documents/DocumentFileAtomicWriteTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-4791.md`
- Created:
  - `docs/done/CODE-REVIEW-4791.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| none |

## Deviations & follow-ups

- None.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3742 tests, 3738 passed, 0 failed, 4 skipped. Failures: none.
- Added: a file with a 255-byte name is written and leaves no temporary file. The existing tests of a failed write still find none.
