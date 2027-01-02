# FEATURE-8652-PHASE03 — Title bar buttons

**Item:** FEATURE-8652 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

Three buttons stand on the right of the title bar, before the window's own:

- **Theme:** the light theme while the dark one is on screen, and the other way round. It goes through `SetThemeAsync`, as the menu does, so it is written and the menu's mark follows.
- **About:** the About dialog.
- **Settings:** the settings page.

`IThemeService` says which theme is on screen, and when that changes, the system's theme included.

## Files/modules touched

- Created:
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Services/ThemeServiceTests.cs`
  - `docs/done/FEATURE-8652-PHASE03.md`
- Modified:
  - `src/Enigma.TextEditor.Desktop/Services/IThemeService.cs`, `ThemeService.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/SettingsMenuViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/Views/MainWindow.axaml`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Infrastructure/FakeThemeService.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/ShellWindowTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-8652.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The icon of the theme button | That of the theme a click brings: a sun in the dark | The tooltip says the same: *Switch to the light theme* |

## Deviations & follow-ups

- The shell disables the three buttons while a dialog is open.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing became wrong. The README tells of the buttons in PHASE07.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-8652-PHASE01.md` (3946 tests, 4 skipped, 0 warnings).
- **This dev:** 0 warnings, 0 errors; 3957 tests, 3953 passed, 0 failed, 4 skipped.
- Tests added: 4: the buttons' place and names; the theme from *System* and back, with the keyboard left in the text; About and Settings; the theme service on the real application.
