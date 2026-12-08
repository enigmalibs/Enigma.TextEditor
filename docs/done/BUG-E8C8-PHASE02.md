# BUG-E8C8-PHASE02 — Select All menus go through vim

**Item:** BUG-E8C8 — Ctrl+A enters visual line mode
**Branch:** `bugfix/bug-e8c8-phase02-select-all-menus`
**Run:** bugfix/2026-12-07-ctrl-a-visual-line

## Summary

The Edit menu's **Select All** and the editor's right-click **Select All** both show `Ctrl+A` and the Vim hint
`ggVG`. They used to call AvaloniaEdit's `SelectAll` directly, which left Vim in NORMAL with everything selected:
PHASE01's bug, by another route. They now take the route Undo and Redo take (BUG-375B):

- `VimEngine.SelectAll()`, public, mirrors `Undo()`:
  - it returns `false` in insert mode and with the command line open;
  - otherwise it drops anything half typed and a pending `Ctrl+W`, and selects the whole buffer in `V-LINE`
    (`SelectWholeBuffer`, from PHASE01);
  - a recording takes it down as `<C-a>`.
- `VimEditorBehavior.SelectAll()` sends it to the engine while Vim is attached. It runs the editor's own select all
  when Vim is off, the editor is read-only, or the engine turns it down.
- `EditorPaneView.SelectAll()` goes through the behaviour when there is one, like `Undo`.
- `MainWindow.OnSelectAllClick` goes through the pane.
- `EditorContextMenu.Attach` takes a `selectAll` action for `MenuSelectAll`, which keeps `editor.CanSelectAll` as its
  enabling.

With Vim on in NORMAL, either menu then `c` empties the document in INSERT. In insert mode and with Vim off, the menus
select everything as before.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Vim/VimEngine.cs`
  - `src/Enigma.TextEditor.Desktop/Views/VimEditorBehavior.cs`
  - `src/Enigma.TextEditor.Desktop/Views/EditorPaneView.axaml.cs`
  - `src/Enigma.TextEditor.Desktop/Views/EditorContextMenu.cs`
  - `src/Enigma.TextEditor.Desktop/Views/MainWindow.axaml`, `src/Enigma.TextEditor.Desktop/Views/MainWindow.axaml.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Vim/VimSelectAllTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/VimSelectAllViewTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/EditorContextMenuTests.cs`
  - `docs/roadmap.md`, `docs/plan/BUG-E8C8.md`
- Created: `docs/done/BUG-E8C8-PHASE02.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A pending `Ctrl+W` when a menu selects all | Dropped, then select all | The undo menus drop it the same way (`StepFromMenu`). A menu click is not the key a `Ctrl+W` waits for |
| How the tests click the Edit menu's item | `x:Name="SelectAllItem"` on it, like `UndoItem` | The tests find menu items by name; the name changes nothing on screen |
| The context menu's enabling | Still `editor.CanSelectAll` | The editor can select all exactly when the engine can: whenever there is a document |

## Deviations & follow-ups

- No deviation from the plan.
- Pre-existing, from the run's baseline (`docs/done/BUG-E8C8-PHASE01.md`): the
  `HexMouseSelectionTests.APressPastTheLastByteOfAShortRow_SelectsItsLastByte` failure and the Windows-only skip.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Checked and left as they are:
  - `README.md`, which says the menus show the Vim keys of the commands that have them, which stays true;
  - the Help, which PHASE01 already gave `Ctrl+A`.
- The release notes are FEATURE-BA57's.

## Build/test evidence

- The run's baseline is recorded in `docs/done/BUG-E8C8-PHASE01.md`: 0 warnings; 3436 tests, 1 failed, 1 skipped.
- **This dev:**
  - `dotnet build Enigma.TextEditor.slnx -c Release --no-incremental`: 0 warnings, 0 errors;
  - `dotnet test --solution Enigma.TextEditor.slnx -c Release`: 3474 tests, 3472 passed, 1 failed, 1 skipped (the
    baseline's).
- Tests added (15):
  - `VimSelectAllTests`, 9 cases for `SelectAll()`:
    - from NORMAL, `vl`, `Vk`, a pending `d` and a pending `Ctrl+W`;
    - turned down in INSERT and with a `:` line open;
    - `c` after it;
    - recorded as `<C-a>`.
  - `VimSelectAllViewTests`, 6 cases through the headless window, each for both the Edit menu's item and the
    right-click item:
    - `V-LINE` then `c`;
    - insert mode;
    - Vim off.
- `EditorContextMenuTests`' missing-item case passes the new `selectAll` argument.
