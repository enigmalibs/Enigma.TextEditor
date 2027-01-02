# FEATURE-8652-PHASE01 — Enigma.Avalonia.Desktop 1.6.0

**Item:** FEATURE-8652 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

Enigma.Avalonia.Desktop goes from 1.4.0 to 1.6.0. No other package moves.

- Since 1.5.0 an entry of the rail draws its own selection, and the list item around it paints nothing. The window's own theme for the entries would have left the page on screen unmarked: it is gone, and the rail uses the library's `SmallIconWithTooltip`.
- The library gives the tooltip and leaves the accessible name to the application: `ShellViewModel` sets it.

## Files/modules touched

- Modified:
  - `Directory.Packages.props`
  - `src/Enigma.TextEditor.Desktop/ViewModels/ShellViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/Views/DialogKeyboard.cs`, `MainWindow.axaml`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/SettingsPageTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-8652.md`
- Created:
  - `docs/done/FEATURE-8652-PHASE01.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The rail without a mark on the selected page | The library's display mode, in this phase | Every commit leaves the window whole; the plan had it in PHASE04 |

## Deviations & follow-ups

- The display mode and the accessible names were planned for PHASE04, which keeps the move to `AddNavigationBar`.
- The icons of the rail are 18 wide instead of 20: the library's size.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing became wrong.

## Build/test evidence

- **Baseline of the run**, at the planning commit: full rebuild, 0 warnings, 0 errors; 3946 tests, 3942 passed, 0 failed, 4 skipped.
- **This dev:** 0 warnings, 0 errors; 3946 tests, 3942 passed, 0 failed, 4 skipped.
- The suite runs in parallel processes, split by test class, and the totals are added up.
- The window was looked at in both themes, from a headless capture.
