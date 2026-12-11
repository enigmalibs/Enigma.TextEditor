# BUG-B555 — Mouse selections enter visual mode

**Status:** IN PROGRESS
**Type:** BUG
**Branch (PHASE01):** `bugfix/bug-b555-phase01-drag-visual`
**Branch (PHASE02):** `bugfix/bug-b555-phase02-menu-edits`
**Run:** feature/2026-12-11-paths-vim-mouse-colours

## Objective

With vim on, a selection made with the mouse is a visual selection, whatever gesture made it — as a double-click on a
word already is. Today a drag in normal mode selects text while the mode stays **normal**: the status chip says
NORMAL, and the next key acts on the caret, not on the selection.

The draft also asks to "check if there are other behaviours like that". The audit below lists them; each gap that
leaves the editor's selection and vim's mode out of step is fixed here.

## Context & constraints

- `Views/VimEditorBehavior.cs` listens to the editor's pointer press and release (bubbling, handled events too), after
  AvaloniaEdit's own handlers have placed the caret and the selection (BUG-47C2):
  - a plain click with nothing selected → `VimEngine.PlaceCaret()` (back onto the line, leaves a visual mode);
  - a double-click → `AdoptSelection(..., linewise: false)` (visual), a triple-click on whole lines → linewise (`V`);
  - **a drag, or a click with Shift, "stays a selection made with the mouse"** — the gap the user hit;
  - only presses on the text view count (`IsOnText`): the line-number margin is ignored.
- `VimEngine.AdoptSelection(anchor, active, linewise)` already turns an editor selection into a visual one (anchor on
  the first character, caret on the last, `ShowSelection`), and refuses in insert mode and with the command line open.
- The Edit menu (`MainWindow.axaml.cs` `OnCut/Copy/PasteClick`) and the editor's own menu (`EditorContextMenu`) call the
  editor's `Cut`/`Copy`/`Paste`/`Delete` directly. In a visual mode the engine is not told: after a Cut the text is
  gone but the mode is still VISUAL, its anchor pointing at text that moved.
- AvaloniaEdit's `TextEditorOptions.EnableTextDragDrop` is on: a press inside a selection starts dragging the text, so
  once a drag makes a visual selection, pressing inside it to start a new one moves text behind vim's back.
  `EnableRectangularSelection` (Alt+drag) makes a block selection, which the engine has no mode for (no `Ctrl+V`).
- Tests: `Views/VimPointerViewTests.cs` (headless pointer gestures on a real editor) and `VimSelectAllViewTests.cs`.

## Audit — pointer and menu gestures with vim on (outside insert mode)

| Gesture | Today | After |
|---|---|---|
| Click | caret placed, visual left | unchanged |
| Double / triple click | visual / linewise visual | unchanged |
| **Drag** | editor selection, mode NORMAL | charwise visual (PHASE01) |
| **Shift+click** (extend from the caret) | editor selection, mode NORMAL | charwise visual (PHASE01) |
| **Drag or Shift+click in a visual mode** | editor selection changes, the engine keeps its old one | the new selection becomes the visual one (PHASE01) |
| **Click / drag on the line numbers** | whole lines selected, mode NORMAL | linewise visual (PHASE01) |
| Alt+drag (block) | block selection, mode NORMAL | unchanged — no block mode; follow-up |
| **Menu Cut / Copy / Paste / Delete in a visual mode** | text edited, mode stays VISUAL | back to normal, as `d`/`y`/`p` (PHASE02) |
| **Press inside a selection and drag** | moves the text (drag-and-drop) | starts a new selection, as in vim (PHASE02) |
| Anything in insert mode | the pointer's selection, insert kept | unchanged (BUG-47C2's decision) |

## Decisions

| Decision | Rationale |
|---|---|
| A drag or a Shift+click that leaves a non-empty, non-rectangular selection is adopted on release as charwise visual | What vim does with `mouse=a`; the release is where the gesture's selection is final (as for the double-click's drag) |
| The same in a visual mode: the pointer's new selection replaces the engine's | One source of truth |
| The line-number margin counts: a click or drag there that selects whole lines becomes linewise visual (`V`) | The margin selects lines; `V` is vim's name for that |
| The mode chip changes on release, not during the drag | AvaloniaEdit owns the selection while the button is down; adopting mid-drag would fight its mouse handler |
| After a menu Cut/Copy/Paste/Delete in a visual mode, the engine leaves the mode (caret placed on the line, as a click would) | Mirrors `d`/`y`/`p` ending a visual mode; the text itself is the editor's |
| While vim is attached, `EnableTextDragDrop` is off, and restored when vim is switched off | Vim has no text drag-and-drop; a press in a selection must start a new one |
| Block selections (Alt+drag) are left alone | The engine has no block mode to adopt them into |

## PHASE01 — Drag & Shift+click go visual

**Status:** DONE

### Steps

1. `VimEditorBehavior.OnPointerReleased`: for a single-click gesture that left a selection (drag or Shift), adopt it
   (`AdoptPointerSelection(1)`, charwise); keep the plain-click → `PlaceCaret` path; skip a `RectangleSelection`.
2. Pointer presses on the `LineNumberMargin` count as gestures (`IsOnText` → `IsOnTextOrLineNumbers`); on release a
   selection that covers whole lines is adopted linewise, whatever the click count.
3. The caret direction (`backwards`) logic already handles a selection dragged upwards; check it for a margin drag.
4. Update the class remarks (the BUG-47C2 paragraph) to the new rule.
5. Tests (headless, `VimPointerViewTests` style): drag right → VISUAL, selection unchanged on screen, `d` deletes it;
   drag left (backwards) → VISUAL with the caret at the start; Shift+click → VISUAL from the old caret; a drag in
   VISUAL LINE → charwise VISUAL over the new selection; a margin click → VISUAL LINE of that line; a margin drag over
   three lines → VISUAL LINE of three; a drag in insert mode stays INSERT; vim off → nothing adopted.

### Acceptance criteria

- With vim on, in normal or a visual mode, a mouse drag or a Shift+click ends in VISUAL with the dragged text
  selected; on the line numbers in VISUAL LINE.
- `d`, `y`, `c` right after act on exactly what the mouse selected.
- Insert mode and vim off behave as before.
- Zero warnings, whole suite green.

## PHASE02 — Menu edits & drags respect vim

**Status:** TODO

### Steps

1. `VimEditorBehavior.AfterMenuEdit()` (public): when attached and in a visual mode, `PlaceCaret()` — which leaves the
   mode, the selection remembered for `gv`. Called after Cut/Copy/Paste/Delete by `EditorContextMenu` (through the
   pane view) and by `MainWindow`'s Edit menu (`EditorPaneView.AfterMenuEdit()`).
2. `VimEditorBehavior.Refresh`: on attach, remember and turn off `Options.EnableTextDragDrop`; on detach, restore it.
3. Tests: in VISUAL, the editor menu's Cut removes the text and the mode is NORMAL; Copy keeps the text and leaves
   VISUAL; the Edit menu's Paste over a visual selection replaces it and leaves VISUAL; with vim on, text drag-and-drop
   is off, and back on when vim is switched off.

### Acceptance criteria

- No menu edit leaves the engine in a visual mode over text that changed.
- With vim on, pressing inside a selection and dragging selects; with vim off, it drags the text as before.
- Zero warnings, whole suite green.

## Out of scope

- A block visual mode (`Ctrl+V`) and adopting Alt+drag block selections (follow-up).
- Mouse gestures in insert mode (kept as BUG-47C2 decided).
- Moving the caret to stay on screen when the wheel scrolls (vim's `scrolloff` behaviour).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Type | BUG | The draft describes a mode left wrong by a gesture | FEATURE |
| When the drag becomes visual | On release | AvaloniaEdit drives the selection while the button is down | On the first move (fights the mouse handler); on the next key |
| Charwise or linewise for a text drag | Charwise (`v`) | What a drag selects | Guess linewise from whole-line coverage |
| Line-number clicks/drags | Linewise (`V`) | The margin selects whole lines | Ignore the margin (today's gap) |
| Menu edits in a visual mode | End the mode afterwards | Mirrors the vim operators; no stale anchor | Route menu Cut/Copy through vim's `d`/`y` (vim registers ≠ clipboard) |
| Text drag-and-drop with vim on | Off while attached | Vim has none; a press in a selection starts a new one | Keep it (moves text behind the engine) |
| Scope of "other behaviours" | The audit table above: pointer and menu paths that desynchronise the mode | The draft's "behaviours like that" | Rewriting vim's mouse model (`mouse=`, `scrolloff`) |
