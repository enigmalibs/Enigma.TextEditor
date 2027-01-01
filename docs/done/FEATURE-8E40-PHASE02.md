# FEATURE-8E40-PHASE02 — Minimap beside the hex rows

**Item:** FEATURE-8E40 — Minimap for the preview & hex view
**Run:** feature/2027-01-01-minimap-preview-hex

## Summary

The hex view has the text's minimap in its vertical scrollbar's place, in a hex tab and in the right panel.

- A press or a drag scrolls to that place, and the wheel over the map scrolls as over the rows.
- The mark is the current row. It follows the keys, the mouse, and bytes that are replaced or cleared.
- **Settings → Minimap** switches every map at once; off, the scrollbars are back.

## Files/modules touched

- Created: `tests/Enigma.TextEditor.Desktop.UnitTests/Views/HexMinimapTests.cs`, `docs/done/FEATURE-8E40-PHASE02.md`
- Modified:
  - `src/Enigma.TextEditor.Core/Settings/AppSettings.cs`
  - `src/Enigma.TextEditor.Desktop/App.axaml`
  - `src/Enigma.TextEditor.Desktop/Views/EditorMinimap.cs`, `EditorPaneView.axaml`, `EditorPaneView.axaml.cs`, `FirstRunView.axaml`, `HexPanelView.axaml`, `HexView.axaml`, `HexView.axaml.cs`, `MinimapScroller.cs`, `SettingsPageView.axaml`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/EditorMinimapTests.cs`
  - `README.md`, `RELEASENOTES.md`, `docs/roadmap.md`, `docs/plan/FEATURE-8E40.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How the view learns the setting | A `ShowMinimap` property, bound by the pane and by the panel | `HexViewModel` knows only bytes, and stays so |
| Where the scrollbar's converter lives | Moved from the pane to `MinimapScroller` | Three views use it |
| The keyboard after a press | Given by `MinimapScroller` to what the view names | The preview needs it as well; the text's map leaves the keyboard alone, as before |

## Deviations & follow-ups

- `AHexTab_HasNoMinimap` was true of the text's map only. It is renamed, and now also checks that the rows have theirs.
- At the default width of the panel, the strip takes 36 pixels of the text column, which was already partly outside it.
- Fix cycles used: 0 of 3.

## Documentation sweep

- `README.md`: the minimap in the settings paragraph.
- `RELEASENOTES.md`: a *Minimap* section in 1.27.0, which is not tagged.
- The hint of the setting, on the settings page and in the welcome dialog.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-8E40-PHASE01.md` (3919 tests, 4 skipped, 0 warnings).
- **This dev:** 0 warnings, 0 errors; 3930 tests, 3926 passed, 0 failed, 4 skipped.
- Tests added: 11, with the real pointer in the real window for the tab and the panel: press, drag, wheel, keyboard, the setting, the mark, an 8 MB file.
- The window was looked at in both themes, from a headless capture.
