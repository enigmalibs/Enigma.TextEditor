# FEATURE-8652-PHASE06 — Shell settings

**Item:** FEATURE-8652 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

Six settings say how the window is laid out. Each shows at once, is written, and is what the next start has.

| Setting | Values | Default |
|---|---|---|
| `MenuBarPlacement` | `BelowTitleBar`, `InTitleBar` | `BelowTitleBar` |
| `NavigationBarSide` | `Left`, `Right`, `Top`, `Bottom` | `Left` |
| `NavigationBarDisplay` | `SmallIcon`, `SmallIconAndTitle`, `LargeIcon`, `LargeIconAndTitle` | `SmallIcon` |
| `ShowWindowTitle` | yes, no | yes |
| `ShowStatusBar` | yes, no | yes |
| `WindowCornerRadius` | 0 to 16 | 6 |

- `ShellPreferences` holds them in the library's terms, and the window binds to it.
- `SettingsMenuViewModel` changes them, as every other preference, and *Reset to defaults* puts them back.
- A hidden status bar comes back while a `:` command or a search is typed, and leaves with it.
- With the menu in the title bar, the title is at most 240 px wide, so a long file name cannot push the menu out.
- The settings page shows them in PHASE07.

## Files/modules touched

- Created:
  - `src/Enigma.TextEditor.Core/Settings/MenuBarPlacement.cs`, `NavigationBarSide.cs`, `NavigationBarDisplay.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/ShellPreferences.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/ShellSettingsTests.cs`
  - `docs/done/FEATURE-8652-PHASE06.md`
- Modified:
  - `src/Enigma.TextEditor.Core/Settings/AppSettings.cs`
  - `src/Enigma.TextEditor.Desktop/Extensions/ServiceCollectionExtensions.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/SettingsMenuViewModel.cs`, `ShellViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/Views/MainWindow.axaml`, `MainWindow.axaml.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Settings/AppSettingsTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Infrastructure/EditorHarness.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/FirstRunTests.cs`, `PreferencesTests.cs`, `ShellTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/SidePanelHexTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-8652.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The names of the four displays | By what is seen: icon size, title or not | The library's names would become part of the settings file, and change with it |

## Deviations & follow-ups

- A settings file from before has the defaults. One written by this version can be read by an earlier one, which ignores the keys it does not know.
- `SidePanelHexTests.Bytes_AreSelectedAndCopied_InThePanel` failed once. It took any text on the clipboard for the copied one, also what an earlier test had left there, while the bytes are still being formatted on another thread. It now waits for the bytes themselves. The application's code was right.
- Fix cycles used: 1 of 3: that test, and a new one that looked for the last menu before the window had drawn a frame.

## Documentation sweep

- Nothing became wrong. The README tells of the settings in PHASE07, with the page that shows them.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-8652-PHASE01.md` (3946 tests, 4 skipped, 0 warnings).
- **This dev:** 0 warnings, 0 errors; 3991 tests, 3987 passed, 0 failed, 4 skipped.
- Tests added: 24: defaults, older files, refused values and unknown keys; each setting in the real window, and a window that starts with all of them changed.
- Two other layouts were looked at, from a headless capture: everything at the top in the dark theme; the bar on the right, without title and status bar, in the light one.
