# FEATURE-8652-PHASE02 — Shell window & menu bar

**Item:** FEATURE-8652 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

The main window is the library's `ShellWindow`.

- Its title bar shows the application's icon and the title, which follows the document.
- The menu is the shell's `MenuBar`, below the title bar. The window's own row for it, its style and its background are gone.
- The dialog, overlay and info bar hosts are the shell's. The dialog's sizes and its Tab cycle are set on `DialogHost`.
- The corner radius is 6. The library applies it on X11 only.
- The shell's right panel is not set. The Markdown preview and the hex view stay in the editor's own.

## Files/modules touched

- Created:
  - `src/Enigma.TextEditor.Desktop/Assets/app-40.png`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/ShellWindowTests.cs`
  - `docs/done/FEATURE-8652-PHASE02.md`
- Modified:
  - `src/Enigma.TextEditor.Desktop/App.axaml.cs`
  - `src/Enigma.TextEditor.Desktop/Views/MainWindow.axaml`, `MainWindow.axaml.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/AppIconTests.cs`, `CompositionRootTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/HexPanelViewModelTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/`: `AboutDialogTests.cs`, `DialogKeyboardTests.cs`, `FileExplorerViewTests.cs`, `FirstRunDialogTests.cs`, `HelpViewTests.cs`, `MainWindowEditorTests.cs`, `SettingsPageTests.cs`, `SidePanelViewTests.cs`, `UnhandledErrorDialogTests.cs`, `VimMenuEditViewTests.cs`, `ZoomGestureTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-8652.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The icon of the title bar | The 40-pixel frame of `app.ico`, as `app-40.png`, drawn at 20 | Exact at 200%, and clean at 100%; the 20-pixel frame would blur at 200% |
| The name of the status bar's element | `MainStatusBar` | `StatusBar` would hide the property of `ShellWindow` |

## Deviations & follow-ups

- The menu is no longer a logical child of the window: the shell places it through its template. Nothing in the application looks for it that way; two test helpers did, and now take it by its name.
- `HexPanelViewModelTests.AnUntitledDocument_IsShownAsItWouldBeSaved` had a race, older than this run: it waited for a caption that the empty document already had. It failed once here, and now waits for the change it checks.
- Fix cycles used: 1 of 3.

## Documentation sweep

- Nothing became wrong: no document describes the title bar or the hosts.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-8652-PHASE01.md` (3946 tests, 4 skipped, 0 warnings).
- **This dev:** 0 warnings, 0 errors; 3953 tests, 3949 passed, 0 failed, 4 skipped.
- Tests added: 7: the title bar's icon and title, the menu's place, Alt+F, no right panel of the shell's, the dialog host, the corners, and the icon's frame.
- The window was looked at in both themes, with a menu open and the preview shown, from a headless capture.
