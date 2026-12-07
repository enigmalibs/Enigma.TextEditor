# BUG-E8C8 — Ctrl+A enters visual line mode

**Status:** IN PROGRESS
**Type:** BUG
**Branch (PHASE01):** `bugfix/bug-e8c8-phase01-ctrl-a-key`
**Branch (PHASE02):** `bugfix/bug-e8c8-phase02-select-all-menus`
**Run:** bugfix/2026-12-07-ctrl-a-visual-line

## Objective

With Vim on, `Ctrl+A` in normal mode selects the whole document but leaves Vim in NORMAL. A full selection in normal
mode is a state Vim's own keys can never reach, and `c` then waits for a motion instead of changing the selection.

`Ctrl+A` in normal mode, or in a visual mode, must select the whole document **as linewise visual mode (`V-LINE`)**,
exactly as `ggVG` does. `Ctrl+A` then `c` changes the whole content and leaves the editor in insert mode. The Edit
menu's **Select All** and the editor's right-click **Select All** do the same.

## Context & constraints

- `VimEditorBehavior.OnKeyDown` translates `Ctrl+A` from its key code into `VimKey.Typed('a', Control)`
  (`VimEditorBehavior.Translate`) and offers it to `VimEngine.HandleKey`. `Dispatch` turns down every key held with
  Control or Alt except the undo keys, `Ctrl+R` and the scroll commands (`VimKeyBindings.ControlActionFor`). The key
  goes on to AvaloniaEdit, whose own `SelectAll` binding selects the text while the engine stays in NORMAL.
- Both Select All menu items already name `ggVG` as their Vim hint (`MainWindow.axaml:204`,
  `EditorPaneView.axaml:215`): the shortcut must do what the hint says.
- Linewise visual is `VimMode.VisualLine`. The status bar shows it as `V-LINE` (`StatusBarViewModel`). The selection is
  the engine's (`VimVisualSelection`): an anchor plus the caret, shown with `ShowSelection()`.
- `c` over a linewise selection removes the lines' text and keeps one line to type on (`Change`, covered by
  `VimVisualTests`: `VcX<Esc>` on `a|bc\ndef` → `|X\ndef`).
- The menus reach the editor directly today: `MainWindow.OnSelectAllClick` → `editor.SelectAll()`, and
  `EditorContextMenu.Attach` → `editor.SelectAll`. Undo and Redo already go through the pane, then through Vim while it
  is on (`EditorPaneView.Undo` → `VimEditorBehavior.Undo` → `VimEngine.Undo`, BUG-375B). Select All follows the same
  route.
- The command line (`VimCommandLine.HandleKey`) turns down every key held with Control or Alt. Insert mode turns down
  everything but `Esc` and the undo keys.
- The hex view feeds its engine a translated key only while a sequence is pending, so its `Ctrl+A` is unchanged.
- Tests: Core cases use `VimScript.Run` with `<C-a>` notation and `FakeVimBuffer`. Window tests use the headless
  `EditorHarness` (`VimEditingTests`, `VimPointerViewTests`, `EditorContextMenuTests`, `MenuVimHintTests`).

## Decisions

- **`V-LINE`, not charwise `VISUAL`.** This matches `ggVG`, the hint both menus show, and gVim's `mswin.vim`, which
  maps `Ctrl+A` to select-*line* mode.
- **The engine owns the key.** In the command modes, `Dispatch` takes `Ctrl+A` the way it takes `Ctrl+R`. The view
  needs no change: a taken key is handled, so AvaloniaEdit never sees it.
- **Where the caret lands is `ggVG`'s.** The anchor goes on the first line's first non-blank and the caret on the last
  line's first non-blank. The desired column is forgotten, and the view follows the caret.
- **The menus go through Vim.** `VimEngine.SelectAll()` returns `false` where the key would be turned down (insert mode,
  an open command line); the editor's own select all then runs, as for undo.

## PHASE01 — Ctrl+A key enters visual line mode

**Status:** DONE

### Steps

1. `VimEngine.Dispatch`: in the branch for keys held with Control or Alt, before the redo test, take `Ctrl+A`, either
   case, without Alt. Reset the parser (a half-typed command is dropped) and select the whole buffer linewise:
   - the anchor on the first line's first non-blank;
   - the caret on the last line's first non-blank;
   - `_desiredColumn` forgotten;
   - `SetMode(VimMode.VisualLine)`, then `ShowSelection()`.

   Put this in a private method (`SelectWholeBuffer`) that PHASE02 reuses. Add an `IsSelectAllKey` helper next to
   `IsUndoKey` and `IsRedoKey`.
2. The `HandleKey` remarks and the `Dispatch` comment name `Ctrl+A` among the keys the contract claims, in the command
   modes only, and say that Vim's own `Ctrl+A` (increment a number) is given up for it.
3. `VimEditorBehavior`'s class remarks: one sentence saying `Ctrl+A` is the engine's in the command modes and the
   editor's in insert mode.
4. `HelpCatalog`, *Visual mode*: add `Keys("Ctrl+A", "Select the whole file, as ggVG does")` after `v, V`.
5. Core tests: a new `VimSelectAllTests` (`VimScript`). Desktop test: through the real window, in
   `VimEditingTests` or a new `VimSelectAllViewTests`.

### Acceptance criteria

- Core, `<C-a>`:
  - in normal mode on a three-line buffer → mode `VisualLine`, every line selected, the caret on the last line's first
    non-blank;
  - `<C-a>cX<Esc>` → the buffer is `X` alone, and `c` entered insert mode;
  - `<C-a>d` → an empty buffer, with every line in the unnamed register, linewise;
  - `<C-a>y` → nothing changes, the register holds every line linewise, NORMAL;
  - from `VISUAL` (`vl<C-a>`) and from `V-LINE` → `V-LINE` over the whole buffer;
  - after `d` or `3` → the half-typed command is dropped and the whole buffer is selected;
  - on an empty buffer → `V-LINE`, and `<C-a>cX<Esc>` → `X`;
  - in insert mode → `HandleKey` returns `false` and the mode stays INSERT;
  - with a `:` line open → `HandleKey` returns `false`, the line stays open and the mode is unchanged;
  - `<C-a><Esc>gv` → the whole buffer, linewise again;
  - a recording `qa<C-a>yq` holds `<C-a>y` in register `a`.
- Desktop, headless window, Vim on:
  - `Ctrl+A` in NORMAL → the status bar shows `V-LINE` and the editor's selection covers the whole document;
  - `c` → `INSERT` and an empty document; typing `new` → the document is `new`;
  - in INSERT, `Ctrl+A` selects everything and stays INSERT;
  - with Vim off, `Ctrl+A` selects everything and typing replaces it (unchanged).
- The Help lists `Ctrl+A` under *Visual mode*.
- Zero warnings; the whole suite is green against the run's baseline.

## PHASE02 — Select All menus go through vim

**Status:** TODO

### Steps

1. `VimEngine.SelectAll()` (public), shaped like `Undo()` / `Redo()`:
   - returns `false` in insert mode and with the command line open;
   - otherwise clears `_windowPending`, runs `SelectWholeBuffer` and returns `true`;
   - while a recording is taking keys, it takes `<C-a>` into it, as `StepFromMenu` takes the undo keys.
2. `VimEditorBehavior.SelectAll()`: `if (!Routed() || !_engine.SelectAll()) _editor.SelectAll();`, documented like
   `Undo`.
3. `EditorPaneView.SelectAll()` (internal): through `_vim` when it is set, otherwise `Editor.SelectAll()`, like `Undo`.
4. `MainWindow.OnSelectAllClick` → `EditPane(view => view.SelectAll())`. `EditorContextMenu.Attach` takes a `selectAll`
   action, with a null check and an updated doc comment, for its `MenuSelectAll` item; `EditorPaneView` passes
   `SelectAll`. The item keeps `editor.CanSelectAll` as its enabling.
5. Update the comments that say only Undo and Redo go through the pane or Vim (`MainWindow`, `EditorContextMenu`).

### Acceptance criteria

- Core, `SelectAll()`:
  - in NORMAL → `true`, `V-LINE` over the whole buffer;
  - in VISUAL → `true`, `V-LINE` over the whole buffer;
  - in INSERT and with a `:` line open → `false`, nothing changes;
  - during a recording → the register holds `<C-a>`.
- Desktop, headless window, Vim on, NORMAL:
  - **Edit → Select All** → `V-LINE` over the whole document; `c` then empties it in INSERT;
  - the right-click menu's **Select All** → the same;
  - in INSERT, either menu selects everything and stays INSERT.
- With Vim off, both menus select everything as before.
- Zero warnings; the whole suite is green against the run's baseline.

## Out of scope

- Vim's own `Ctrl+A` / `Ctrl+X` (increment and decrement a number).
- `Ctrl+A` while the `:` or `/` line is open. It still goes to the editor, as every key held with Control does there.
  This is a follow-up if it matters.
- The hex view's selection and its `Ctrl+A`.
- A drag selection entering visual mode (BUG-47C2 kept it in normal mode).
- Release notes: they are FEATURE-BA57's.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Charwise or linewise visual | Linewise, `V-LINE` | Vim's idiom for "select all" is `ggVG`, and both Select All menu items already name it as their hint. gVim's `mswin.vim` maps `Ctrl+A` to `gggH<C-O>G`, select-*line* mode. A whole-file yank then puts back as lines | Charwise `VISUAL`: VSCodeVim and IdeaVim end there only because they adopt any IDE selection charwise, not by design for `Ctrl+A` |
| Type | `BUG` | Today the key leaves a full selection in NORMAL, which no Vim key can produce, and `c` cannot act on it. The double-click had the same defect (BUG-47C2) | `FEATURE` |
| Where the fix lives | The engine's `Dispatch` takes `Ctrl+A` in the command modes | The engine owns the mode, the anchor and the caret rule. One place serves keys, macros and menus, and it is unit-testable in Core | Letting AvaloniaEdit select, then `AdoptSelection` (two owners of one state; it does nothing on an empty document); a view-only shortcut (not recordable, not Core-testable) |
| Vim's own `Ctrl+A` (increment) | Given up for select all | It is not implemented, and the editor's `Ctrl+A` is what users expect, as with `Ctrl+F` (BUG-B026) and `Ctrl+Y` (BUG-C6A9) | Implementing increment on `Ctrl+A` (contradicts the draft) |
| Caret and anchor | First line's first non-blank to the last line's first non-blank | Where `ggVG` leaves them, with `startofline` | The caret at the end of the document (not a normal-mode position) |
| Visual modes | `Ctrl+A` reselects the whole document as `V-LINE` | "Select all" means the same whatever is selected | Turning the key down in visual modes |
| Half-typed command | Dropped | The selection is what the next key acts on, as `AdoptSelection` does | Applying a pending operator to the whole file (`d<C-a>` is not Vim) |
| Empty document | `V-LINE` on its one line | `ggVG` does that in Vim, and `c` must still enter insert mode | Doing nothing |
| Insert mode | Unchanged: the editor's select all, INSERT kept | The draft is about normal mode, and insert mode is ordinary typing | Leaving insert mode |
| Command line open | Unchanged | The line turns down every Control key; changing it is outside the draft | Swallowing `Ctrl+A` there |
| Menus | Through Vim, like Undo and Redo | A menu item must do what its shortcut does, and both show `Ctrl+A` | Keyboard only |
| Phasing | Two phases: the key, then the menus | Each is a small reviewable commit, and the key alone fixes the draft's case | One phase |
| Macros | `<C-a>` is recorded, from the key and from the menus | A taken key is recorded; the undo menus already record their key | Not recording |
