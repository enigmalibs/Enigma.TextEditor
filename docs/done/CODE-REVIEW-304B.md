# CODE-REVIEW-304B — [Low] Size in too-large message is off

**Item:** CODE-REVIEW-304B — [Low] Size in too-large message is off
**Branch:** `review/code-review-304b-too-large-message`
**Run:** feature/2026-12-31-packages-review-release

## Summary

`FileTooLargeException` cut both sizes to whole megabytes and could say *is 32 MB. The editor opens text files up to 32 MB*. A file one byte over the limit is now said to be 32.1 MB.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Documents/FileTooLargeException.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Documents/DocumentFileTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-304B.md`
- Created:
  - `docs/done/CODE-REVIEW-304B.md`

## Decisions taken at build time

None beyond the plan.

## Deviations & follow-ups

- None.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3782 tests, 3778 passed, 0 failed, 4 skipped. Failures: none.
- Added: the whole message one byte over the limit, and three sizes above it.
