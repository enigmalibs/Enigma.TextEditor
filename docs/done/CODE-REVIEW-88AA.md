# CODE-REVIEW-88AA — [Medium] Reopen with encoding drops text

**Item:** CODE-REVIEW-88AA — [Medium] Reopen with encoding drops text
**Branch:** `review/code-review-88aa-reopen-drops-text`
**Run:** feature/2026-12-31-packages-review-release

## Summary

*Reopen with encoding* asks about unsaved changes, then reads the file. What was typed during that read, on a slow disk or a network share, was replaced without a question, and the undo history with it. The buffer's version is now compared before and after the read: when it moved, nothing is replaced and a message says why.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs`
  - `src/Enigma.TextEditor.Desktop/Services/IDocumentService.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Services/DocumentServiceTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-88AA.md`
- Created:
  - `docs/done/CODE-REVIEW-88AA.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How the user is told | The error dialog the service already uses | The command did not do what was asked; a status line message is easy to miss |

## Deviations & follow-ups

- None.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3750 tests, 3746 passed, 0 failed, 4 skipped. Failures: none.
- Added: text typed during the read of an 8 MB file is kept, can still be undone, and the message is shown; the next reopen works.
