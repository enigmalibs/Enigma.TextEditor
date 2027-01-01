# FEATURE-99BC-PHASE03 — Right panel & its openers

**Item:** FEATURE-99BC — Markdown preview in a right panel
**Run:** feature/2027-01-01-right-panel-markdown-hex

## Summary

The Markdown preview can be opened, in a new panel on the right of the panes.

- Four openers, one switch: **View → Markdown Preview**, the text's right-click menu, Ctrl+Shift+V, and a button first on the status bar. The button and both menus' marks show the same state.
- `SidePanelViewModel` holds which view is open and whether it is on screen. Hiding (») keeps the view and its place; closing (×, top right) forgets them. The workspace gives it the active tab, and the panes reach it through `IPaneHost`.
- The panel starts with half of the panes' room, is resized by its edge, and comes back with the share it was left at. Both sides keep at least 160 pixels.
- Opening it leaves the keyboard in the text. F6 goes to the panel and back, Esc goes back, and hiding or closing it hands the keyboard back.
- The preview starts at the block the caret is in, unless that block is on the first screen anyway.

## Files/modules touched

- Created:
  - `src/Enigma.TextEditor.Desktop/ViewModels/SidePanelContent.cs`, `SidePanelViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/Views/SidePanelView.axaml`, `SidePanelView.axaml.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/SidePanelViewModelTests.cs`, `Views/SidePanelViewTests.cs`
  - `docs/done/FEATURE-99BC-PHASE03.md`
- Modified:
  - `src/Enigma.TextEditor.Desktop/Extensions/ServiceCollectionExtensions.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/EditorPaneViewModel.cs`, `HelpCatalog.cs`, `IPaneHost.cs`, `MarkdownPreviewViewModel.cs`, `WorkspaceViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/Views/EditorPaneView.axaml`, `EditorPaneView.axaml.cs`, `MainWindow.axaml`, `MainWindow.axaml.cs`, `MarkdownPreviewView.axaml`, `MarkdownPreviewView.axaml.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/CompositionRootTests.cs`, `Infrastructure/EditorHarness.cs`, `ViewModels/EditorPaneViewModelTests.cs`, `Views/EditorContextMenuTests.cs`
  - `README.md`, `docs/roadmap.md`, `docs/plan/FEATURE-99BC.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A way in for the keyboard | F6, both ways | Tab types a tab in the text, so the panel, and the checkboxes to come, could not be reached without the mouse |
| Where the preview opens | At the caret's block | The user wants to see what they are writing; the top would be wrong in a long document |
| The panes' minimum beside the panel | 160 pixels, 240 without it | At the smallest window, with the explorer shown, 240 would push the × off the window |
| A tab without a preview while the panel is shown | The panel stays, with a sentence, and its button still hides it | Closing and opening it as tabs change would move the text each time |

## Deviations & follow-ups

- The width is kept after a close as well as after a hide: it is a taste, not a place.
- Fix cycles used: 0 of 3. One new test clicked a menu item and also ran its command; the test was corrected.

## Documentation sweep

- `README.md`: a *Markdown preview* paragraph, the explorer's button no longer called the first, the status bar's list, the zoom.
- The key bindings help: Ctrl+Shift+V, F6, and Esc from the panel.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-99BC-PHASE01.md` (3783 tests, 4 skipped, 0 warnings).
- **This dev:** 0 warnings, 0 errors; 3845 tests, 3841 passed, 0 failed, 4 skipped.
- Looked at: the whole window, rendered headless, with the panel open.
- Tests added: 17.
