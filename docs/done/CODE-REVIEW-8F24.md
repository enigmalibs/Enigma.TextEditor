# CODE-REVIEW-8F24 — [Low] Autosave can forget a newer save

**Item:** CODE-REVIEW-8F24 — [Low] Autosave can forget a newer save
**Branch:** `review/code-review-8f24-autosave-saved-state`
**Run:** feature/2026-12-31-packages-review-release

## Summary

An autosave that was reported after a newer save recorded its own, older session as the one on the disk. A window back in that older state then looked saved. `SessionAutosave.RecordSaved` compares the numbers of the two captures.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Desktop/Services/SessionAutosave.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Services/SessionAutosaveTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-8F24.md`
- Created:
  - `docs/done/CODE-REVIEW-8F24.md`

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
- The whole suite, both test projects run as parallel processes: 3768 tests, 3764 passed, 0 failed, 4 skipped. Failures: none.
- Added: a background write reported after a newer one; the next tick writes the older state again.
