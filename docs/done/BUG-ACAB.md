# BUG-ACAB — Tooltips cover title bar & rail items

**Run:** bugfix/2027-01-02-tooltip-placement

## Summary

Enigma.Avalonia.Desktop goes from 1.6.0 to 1.7.0. The tooltip of a title bar button opens under it, and the tooltip of an entry of the navigation bar beside it. They no longer take the click meant for the item or the next one. No other package moves.

With the navigation bar at the top, the editor places the tooltips itself, below the bar: the library's place, above, is over the menu.

## Files/modules touched

- Modified:
  - `Directory.Packages.props`
  - `src/Enigma.TextEditor.Desktop/Views/MainWindow.axaml`
  - `docs/roadmap.md`, `docs/plan/BUG-ACAB.md`
- Created:
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/ToolTipPlacementTests.cs`
  - `docs/done/BUG-ACAB.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The bar at the top | A style of the editor's: `Bottom` | With the menu below the title bar, the library's `Top` put the tooltip of *Files* over the *File* menu, whose first click was lost. 1.6.0 did not do that. `Bottom` is what the library's release notes advise for a bar under the title bar |
| The window of these tests | Closed even when the test fails | A tooltip left open by a failed test changed what the next one saw |

## Deviations & follow-ups

- The plan left the bar at the top to the library, and had no change in the editor's XAML. See the first decision.
- The tooltips still cover what is beside the bar: the explorer or the text, or the first tab with the bar at the top and the explorer hidden. The pointer has to go through the tooltip to get there.
- Looked at headless only, where a tooltip is drawn in the window. Not run on a real display in this run, nor on Windows or macOS.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing became wrong: the README does not say where a tooltip opens.

## Build/test evidence

- **Baseline of the run**, at the planning commit: full rebuild, 0 warnings, 0 errors; 3994 tests, 3990 passed, 0 failed, 4 skipped.
- **This dev:** full rebuild, 0 warnings, 0 errors; 4002 tests, 3998 passed, 0 failed, 4 skipped.
- Tests added: 8, in the editor's own window.
  - On 1.6.0, the title bar's buttons, the next button's press and three sides of the bar fail. The fourth side, the top, failed there too before the style.
  - On 1.7.0 without the style, the two tests of the bar at the top fail.
- From here on the suite runs as seven parallel processes, split by test class, and the totals are added up.
