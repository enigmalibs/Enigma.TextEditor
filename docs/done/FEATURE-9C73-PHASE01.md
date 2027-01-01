# FEATURE-9C73-PHASE01 — Hex view on its own view-model

**Item:** FEATURE-9C73 — Hex view in the right panel
**Run:** feature/2027-01-01-right-panel-markdown-hex

## Summary

The hex view no longer needs a tab or a pane. Nothing changes for the user.

- `HexViewModel` has the bytes, the current row, the selection and the copies, which were the tab's. A tab exposes one.
- `HexViewModel.Replace` puts a newer version of the bytes under the view: the row, the selection and the scroll stay, cut to the new length. `Clear` forgets them.
- Without a pane, the view has no Vim engine: `j`, `k`, `gg` and `G` still move with Vim on, and its other keys do nothing.

## Files/modules touched

- Created:
  - `src/Enigma.TextEditor.Desktop/ViewModels/HexViewModel.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/HexViewReplaceTests.cs`
  - `docs/done/FEATURE-9C73-PHASE01.md`
- Modified:
  - `src/Enigma.TextEditor.Desktop/Services/WorkspaceSession.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/EditorTabViewModel.cs`, `StatusBarViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/Views/EditorPaneView.axaml`, `EditorPaneView.axaml.cs`, `HexView.axaml`, `HexView.axaml.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/HexCopyTests.cs`, `SessionRestoreTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/HexCopyMenuTests.cs`, `HexMouseSelectionTests.cs`, `HexSelectionViewTests.cs`, `HexViewTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-9C73.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A text tab's `Hex` | A view-model over nothing | Nobody has to ask whether there is one |
| Keeping the scroll | The view puts the offset back after its list starts over | The list scrolls to its current row by itself, which may be far from what is on screen |

## Deviations & follow-ups

- The session file is unchanged: `HexRow` is still its name there.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing became untrue.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-99BC-PHASE01.md` (3783 tests, 4 skipped, 0 warnings).
- **This dev:** 0 warnings, 0 errors; 3902 tests, 3898 passed, 0 failed, 4 skipped.
- Tests added: 4. The existing hex tests pass, changed only in the names of the members that moved.
