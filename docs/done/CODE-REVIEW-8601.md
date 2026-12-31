# CODE-REVIEW-8601 — [Low] Static file I/O not documented

**Item:** CODE-REVIEW-8601 — [Low] Static file I/O not documented
**Branch:** `review/code-review-8601-static-io-exception`
**Run:** feature/2026-12-31-packages-review-release

## Summary

Five classes of Core do file I/O and are static, against the house rule. It is on purpose, and is now written where the project's other deviations are: they hold no state, take the path they work on, and are tested on real files. What keeps state or has to be substituted goes behind an interface.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Enigma.TextEditor.Core.csproj`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-8601.md`
- Created:
  - `docs/done/CODE-REVIEW-8601.md`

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
- The whole suite, both test projects run as parallel processes: 3752 tests, 3748 passed, 0 failed, 4 skipped. Failures: none.
- Read again: none of the five classes has a static field that is not `readonly` or `const`.
