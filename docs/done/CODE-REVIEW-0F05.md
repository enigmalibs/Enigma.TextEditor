# CODE-REVIEW-0F05 — [Low] Heavy work on UI thread at start

**Item:** CODE-REVIEW-0F05 — [Low] Heavy work on UI thread at start
**Branch:** `review/code-review-0f05-lazy-startup-work`
**Run:** feature/2026-12-31-packages-review-release

## Summary

The settings page measured every installed face inside the property its dropdown is bound to. `PreferencesViewModel.Fonts` now starts with the default and the saved face, measures the rest on the thread pool, and announces the full list. The dropdown keeps its selection.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Desktop/Services/MonospaceFonts.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/PreferencesViewModel.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/EditorFontTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-0F05.md`
- Created:
  - `docs/done/CODE-REVIEW-0F05.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Whether to defer the language catalog | No | 35 to 41 ms once, in a start that needs it for the first file it opens; a second one takes 3 ms, so most of it is code being loaded |
| Whether fonts may be measured off the UI thread | Yes | Four pool threads and the UI thread measured every face at the same time in 8 fresh processes, and all five lists were equal every time |

## Deviations & follow-ups

- Measuring showed that the list offers faces without Latin letters as monospace: planned as an item of its own.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3775 tests, 3771 passed, 0 failed, 4 skipped. Failures: none.
- Measured in fresh Release processes on this machine (563 families): the font list 570 to 583 ms the first time and about 20 ms after, the built-in face 45 to 48 ms, the language catalog 35 to 41 ms.
- Added: the dropdown shows its selection at once, keeps it when the faces arrive, and lets one of them be chosen. Changed: the font list test expects the two entries first.
