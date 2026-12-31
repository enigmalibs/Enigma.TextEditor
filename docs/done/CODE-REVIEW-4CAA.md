# CODE-REVIEW-4CAA — [Low] N% overflows on large counts

**Item:** CODE-REVIEW-4CAA — [Low] N% overflows on large counts
**Branch:** `review/code-review-4caa-percent-overflow`
**Run:** feature/2026-12-31-packages-review-release

## Summary

`99999%` in a file of 30,000 lines overflowed an `int` and went to the first line. `VimRanges.PercentLine` now computes in `long`. The product of two counts, as in `50000d50000j`, overflowed the same way before it was limited, and is fixed with it.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Vim/KeySequenceParser.cs`
  - `src/Enigma.TextEditor.Core/Vim/VimRanges.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Vim/VimBracketParagraphTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-4CAA.md`
- Created:
  - `docs/done/CODE-REVIEW-4CAA.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Whether to fix the product of two counts here | Yes | Same cause, one line, found while tracing where the count comes from |

## Deviations & follow-ups

- None.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3779 tests, 3775 passed, 0 failed, 4 skipped. Failures: none.
- Added: `99999%`, `d99999%` and `50000d50000j` over 30,000 lines.
