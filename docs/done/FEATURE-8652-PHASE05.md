# FEATURE-8652-PHASE05 — Shell status bar

**Item:** FEATURE-8652 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

The status bar is the library's `ShellStatusBar`, with the same items in the same order and at the same size.

- Left: the three toggles, the mode, then the message line or the command line. Right: the items of the document and the font size.
- The library centres its two ends and only clips what is too long. Two styles of the window make both ends as high as the bar, and give the message line the room that is left. A button is so pressed over the whole height, and a long message ends with an ellipsis, as before.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Desktop/Views/MainWindow.axaml`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/CompositionRootTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/MainWindowEditorTests.cs`, `SettingsPageTests.cs`, `SidePanelViewTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-8652.md`
- Created:
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/ShellStatusBarTests.cs`
  - `docs/done/FEATURE-8652-PHASE05.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The layout of the two ends | Styled through the template's parts, `PART_LeftItems` and `PART_RightItems` | The alternative is a template of our own, which would stop following the library's |

## Deviations & follow-ups

- The two styles rely on the names of two parts of the library's template. If a later version renames them, `ShellStatusBarTests` fails.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing became wrong: the README lists the same items in the same order.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-8652-PHASE01.md` (3946 tests, 4 skipped, 0 warnings).
- **This dev:** 0 warnings, 0 errors; 3967 tests, 3963 passed, 0 failed, 4 skipped.
- Tests added: 10: the bar's place and height, the height of its eight buttons, and a long message in a narrow window.
- The window was looked at in both themes, from a headless capture.
