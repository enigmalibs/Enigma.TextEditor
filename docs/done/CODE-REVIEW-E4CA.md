# CODE-REVIEW-E4CA — [Low] Invalid paths escape the handlers

**Item:** CODE-REVIEW-E4CA — [Low] Invalid paths escape the handlers
**Branch:** `review/code-review-e4ca-invalid-path-handling`
**Run:** feature/2026-12-31-packages-review-release

## Summary

`DocumentService` resolved paths before the `try` that handles their failure, so an invalid one ended in the unexpected-error dialog. `ResolveAsync` now resolves it first, logs the failure and shows *This file could not be opened* (or *saved*).

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs`
  - `src/Enigma.TextEditor.Desktop/Services/IDocumentService.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Services/DocumentServiceTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-E4CA.md`
- Created:
  - `docs/done/CODE-REVIEW-E4CA.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| `CreateForMissingFile`, which the plan named too | Still throws, and says so on the interface | It reads nothing, and its one caller passes a path `StartupFiles` has resolved: an invalid one there is a bug, not a user's mistake |

## Deviations & follow-ups

- None.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3767 tests, 3763 passed, 0 failed, 4 skipped. Failures: none.
- Added: a path with a null character, opened as text, as hex and saved under: the ordinary message each time, and no exception.
