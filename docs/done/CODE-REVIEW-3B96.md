# CODE-REVIEW-3B96 — [Low] macOS path case handled two ways

**Item:** CODE-REVIEW-3B96 — [Low] macOS path case handled two ways
**Branch:** `review/code-review-3b96-macos-path-case`
**Run:** feature/2026-12-31-packages-review-release

## Summary

The explorer compared paths exactly on macOS while the open documents ignored case, so renaming `a.txt` to `A.txt` was refused there as a name already taken. `FilePaths.Comparison` and `FilePaths.Comparer` are now the only rule; `DocumentRegistry.PathComparison` and the copy in `StartupFiles` are gone.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Documents/StartupFiles.cs`
  - `src/Enigma.TextEditor.Core/Files/FileNameValidation.cs`
  - `src/Enigma.TextEditor.Core/Files/FileOperations.cs`
  - `src/Enigma.TextEditor.Core/Files/FilePaths.cs`
  - `src/Enigma.TextEditor.Desktop/Services/DiskChangeWatcher.cs`
  - `src/Enigma.TextEditor.Desktop/Services/DocumentRegistry.cs`
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-3B96.md`
- Created:
  - `tests/Enigma.TextEditor.Core.UnitTests/Files/FilePathsTests.cs`
  - `docs/done/CODE-REVIEW-3B96.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Systems that are neither Windows, macOS nor Linux | Exact | Their file systems are; the documents ignored case there, the explorer did not |

## Deviations & follow-ups

- Not run on macOS: the rename comes from reading the code. The new test checks the rule of whichever system it runs on.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3783 tests, 3779 passed, 0 failed, 4 skipped. Failures: none.
- Added: the comparer and the comparison agree, and follow the system the test runs on.
- A search for the old rule over `src` finds nothing.
