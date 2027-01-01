# FEATURE-9C73-PHASE03 — Hex in the panel & its openers

**Item:** FEATURE-9C73 — Hex view in the right panel
**Run:** feature/2027-01-01-right-panel-markdown-hex

## Summary

The right panel shows the bytes of the active document, saved or not, in the place of the Markdown preview.

- It opens from **View → Hex View**, Ctrl+Shift+H, the text's right-click menu, and a toggle right after the preview's on the status bar. All four are one switch.
- Opening one view replaces the other, at the same width, and both buttons follow.
- The header says which bytes these are. Selecting, copying, the Vim motions, F6, Esc and the zoom work as they do elsewhere.
- Fixed on the way, in hex tabs too: after an arrow key, `G` or `gg` across a long file lost the keyboard.

## Files/modules touched

- Created:
  - `src/Enigma.TextEditor.Desktop/Views/HexPanelView.axaml`, `HexPanelView.axaml.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/SidePanelHexTests.cs`
  - `docs/done/FEATURE-9C73-PHASE03.md`
- Modified:
  - `src/Enigma.TextEditor.Desktop/Extensions/ServiceCollectionExtensions.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/HelpCatalog.cs`, `HexPanelViewModel.cs`, `SidePanelContent.cs`, `SidePanelViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/Views/EditorPaneView.axaml`, `HexView.axaml`, `HexView.axaml.cs`, `MainWindow.axaml`, `MainWindow.axaml.cs`, `SidePanelView.axaml`, `SidePanelView.axaml.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Infrastructure/EditorHarness.cs`, `ViewModels/HexPanelViewModelTests.cs`, `Views/EditorContextMenuTests.cs`, `Views/HexViewTests.cs`
  - `README.md`, `SECURITY.md`, `docs/roadmap.md`, `docs/plan/FEATURE-9C73.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Rows wider than the panel | A horizontal scroll bar, in hex tabs too | A row does not wrap, and the text column would be out of reach |
| The keyboard lost after `G` | Fixed here, in the shared view | The panel's own test found it; a hex tab had it as well |

## Deviations & follow-ups

- At the default width of a 1100-pixel window, the text column is partly outside the panel: scroll, or widen the panel.
- Fix cycles used: 0 of 3. The lost keyboard was found and fixed before the first whole run.

## Documentation sweep

- `README.md`: the hex view's paragraph, the status bar's list, what follows a change on the disk.
- `SECURITY.md`: the hex viewer's line names both places.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-99BC-PHASE01.md` (3783 tests, 4 skipped, 0 warnings).
- **This dev:** 0 warnings, 0 errors; 3919 tests, 3915 passed, 0 failed, 4 skipped.
- Tests added: 9, in the real window: each opener on a saved and an untitled document, each view replacing the other, selecting and copying, the keyboard with and without Vim, a hex tab, a save. The one for the lost keyboard in a hex tab was seen failing without the fix.
- The window was looked at in both themes, from a headless capture.
