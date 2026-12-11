# BUG-B555-PHASE02 — Menu edits & drags respect vim

**Item:** BUG-B555 — Mouse selections enter visual mode
**Branch:** `bugfix/bug-b555-phase02-menu-edits`
**Run:** feature/2026-12-11-paths-vim-mouse-colours

## Summary

Two more ways the editor changed text under a visual selection without vim knowing are closed:

- **Menu edits.** After the editor menu's Cut, Copy, Paste or Delete, or the Edit menu's Cut, Copy or Paste:
  - in a visual mode, the engine leaves it, as `d`/`y`/`p` would: the caret goes where a click would put it, and the
    selection is remembered for `gv`;
  - the new entry point is `VimEditorBehavior.AfterMenuEdit()`, reached through `EditorPaneView.AfterMenuEdit()`;
  - `EditorContextMenu.Attach` takes an `afterEdit` action;
  - `MainWindow.Edit` calls it after each edit;
  - outside a visual mode nothing changes; insert mode keeps its caret after a paste.
- **Press inside a selection.** With vim on, a plain left press inside the selection no longer picks the text up to
  move it:
  - a tunnelling press handler lets go of the selection before AvaloniaEdit sees the press;
  - the press then starts a new selection, as anywhere else, and PHASE01 makes it visual on release.

## Files/modules touched

- Created:
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/VimMenuEditViewTests.cs`
  - `docs/done/BUG-B555-PHASE02.md`
- Modified:
  - `src/Enigma.TextEditor.Desktop/Views/VimEditorBehavior.cs`
  - `src/Enigma.TextEditor.Desktop/Views/EditorContextMenu.cs`
  - `src/Enigma.TextEditor.Desktop/Views/EditorPaneView.axaml.cs`
  - `src/Enigma.TextEditor.Desktop/Views/MainWindow.axaml.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/EditorContextMenuTests.cs`
  - `docs/roadmap.md`, `docs/plan/BUG-B555.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How to stop text drag-and-drop with vim on | Clear the selection in a tunnelling press (plain left single press on the text, selection not empty), before AvaloniaEdit's handler | Turning `EnableTextDragDrop` off (the plan) also sets the text area's `AllowDrop` to false, which refuses the pane's file drops |
| Which presses | Only a plain left single press on the text, not with Shift | Shift extends the selection; a double-click's first press has already cleared it |
| Menu edit in insert mode | Left alone | The plan's rule is visual modes only; insert mode owns its caret |

## Deviations & follow-ups

- **Deviation (plan step 2):**
  - the plan turned `TextEditorOptions.EnableTextDragDrop` off while vim was attached;
  - the first full run showed that this also turns off the text area's `AllowDrop` in AvaloniaEdit;
  - four `FileDropViewTests` failed: no file drop on the editor;
  - fix cycle 1 replaced it with the tunnelling press;
  - with vim on, text and files dropped from elsewhere still land; vim off is untouched.
- **Follow-up:** the Edit menu has no Delete item. The editor menu's Delete is covered.

## Documentation sweep

- Checked, nothing made untrue: `README.md` (no text drag-and-drop or menu/vim sentence), the key bindings help,
  `RELEASENOTES.md`, `docs/RELEASE.md`.
- Edited: none.

## Build/test evidence

- Baseline: see `docs/done/FEATURE-C6A8-PHASE01.md`.
- First full run: 3531 total, 4 failed:
  - `FileDropViewTests.Dropping_OnThePaneWithoutTheKeyboard_…`
  - `FileDropViewTests.Hovering_OffersACopyForFiles_…`
  - `FileDropViewTests.CarriedFiles_NearAnotherPanesEdge_…`
  - `FileDropViewTests.AFolderDropped_NearAnEdge_…`
- After fix cycle 1:
  - `dotnet build Enigma.TextEditor.slnx`: 0 warnings, 0 errors;
  - `dotnet test --solution Enigma.TextEditor.slnx`: 3531 total, 3529 passed, 0 failed, 2 skipped (the baseline's).
- Tests added (6, `VimMenuEditViewTests`):
  - editor-menu Cut in VISUAL removes the text and ends the mode, and `x` acts on the new text;
  - Copy in V-LINE keeps the text, ends the mode, and `gv` brings the selection back;
  - Edit-menu Paste over a visual selection replaces it and ends the mode;
  - Cut in insert mode stays in INSERT;
  - the editor still accepts drops with vim on;
  - a press inside a selection followed by a drag selects anew without moving the text. With the fix commented out,
    this test failed (the text was moved), so it detects the regression.
- Fix cycles used: 1 of 3.
