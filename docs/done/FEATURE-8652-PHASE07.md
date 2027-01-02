# FEATURE-8652-PHASE07 — Shell section on the settings page

**Item:** FEATURE-8652 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

The settings page has a *Shell* card, after *Appearance*, with a row for each of the six shell settings: the menu bar, the side and the entries of the navigation bar, the title, the status bar and the rounded corners. Each applies at once, and *Reset to defaults* puts them back.

The corners' row is there on Linux only. Elsewhere the system draws the window's frame, and the setting would change nothing.

## Files/modules touched

- Modified:
  - `README.md`
  - `src/Enigma.TextEditor.Desktop/ViewModels/PreferencesViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/Views/SettingsPageView.axaml`, `SettingsPageView.axaml.cs`
  - `src/Enigma.TextEditor.Desktop/Views/FirstRunView.axaml`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/PreferencesTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/SettingsPageTests.cs`, `ShellSettingsTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-8652.md`
- Created:
  - `docs/done/FEATURE-8652-PHASE07.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The welcome dialog's pointer to the settings | The gear in the title bar | The navigation bar can be on any side now, and the gear in the title bar is always there |

## Deviations & follow-ups

- The six settings are on the page only, not in the Settings menu.
- Fix cycles used: 0 of 3.

## Documentation sweep

- `README.md`, *Settings*: the new card, the three buttons of the title bar, and the navigation bar under its new name.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-8652-PHASE01.md` (3946 tests, 4 skipped, 0 warnings).
- **This dev:** 0 warnings, 0 errors; 3993 tests, 3989 passed, 0 failed, 4 skipped.
- Tests added: 2: the card's controls in the real window, with the reset, and the corners' row. The tests of every preference and of an unchanged value cover the new ones too.
- The card was looked at in the dark theme, from a headless capture.
