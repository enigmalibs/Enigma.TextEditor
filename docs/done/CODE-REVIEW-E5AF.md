# CODE-REVIEW-E5AF — [Low] Manual backing field in first run

**Item:** CODE-REVIEW-E5AF — [Low] Manual backing field in first run
**Branch:** `review/code-review-e5af-first-run-field`
**Run:** feature/2026-12-31-packages-review-release

## Summary

`FirstRunViewModel.Theme` is now written as every other observable property of the solution. It starts through its setter, so the theme the window is already in is applied once more when the dialog is built; `App` set the same variant from the same settings before, so nothing is repainted.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Desktop/ViewModels/FirstRunViewModel.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/FirstRunTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-E5AF.md`
- Created:
  - `docs/done/CODE-REVIEW-E5AF.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How the choice starts from the settings | Through the setter | A flag to skip the first application would be a second hidden field |

## Deviations & follow-ups

- None.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3771 tests, 3767 passed, 0 failed, 4 skipped. Failures: none.
- Changed: the test that counted no application before the dialog now expects one, of the settings' own theme.
