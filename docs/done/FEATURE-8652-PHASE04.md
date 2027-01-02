# FEATURE-8652-PHASE04 — Shell navigation bar

**Item:** FEATURE-8652 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

The rail is the shell's navigation bar, on the left, with small icons and tooltips.

- It is added with `AddNavigationBar`, which gives it the shape of the side it is on, also when that side changes.
- No navigation service is given: the window shows one page and hides the other, as before, so the editor area stays where it is.
- The window's content is now the two pages alone.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Desktop/Views/MainWindow.axaml`, `MainWindow.axaml.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/SettingsPageTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-8652.md`
- Created:
  - `docs/done/FEATURE-8652-PHASE04.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The status bar, still in the window's content | Given to the shell in this phase, as it is | The rail would otherwise run down to the bottom of the window, beside the bar |

## Deviations & follow-ups

- The display mode and the accessible names came with PHASE01.
- The rail is made in the code-behind, so it is a property of the window, `Rail`, and no longer a named element of the markup.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing became wrong.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-8652-PHASE01.md` (3946 tests, 4 skipped, 0 warnings).
- **This dev:** 0 warnings, 0 errors; 3957 tests, 3953 passed, 0 failed, 4 skipped.
- The test of the rail's place now also checks the shell's side and display mode.
- The window was looked at in both themes, from a headless capture.
