# BUG-B555-PHASE01 — Drag & Shift+click go visual

**Item:** BUG-B555 — Mouse selections enter visual mode
**Branch:** `bugfix/bug-b555-phase01-drag-visual`
**Run:** feature/2026-12-11-paths-vim-mouse-colours

## Summary

With vim on, any pointer gesture that leaves text selected now hands the selection to the engine as a visual one, as
a double-click already did:

- **Charwise visual:** a drag on the text and a Shift+click, in normal mode or a visual mode, where the new selection
  replaces the engine's.
- **Linewise visual (`V`):** a click or a drag on the line numbers.
- **Unchanged:**
  - a plain click places the caret and ends a visual mode;
  - insert mode keeps the pointer's selection and stays in insert;
  - an Alt+drag block selection is left to the editor, since the engine has no block mode.

`VimEditorBehavior` changes:
- the press now counts on the `LineNumberMargin` as well as on the text view;
- the release adopts any non-empty selection;
- `AdoptPointerSelection` takes `linewise` instead of a click count and skips a `RectangleSelection`;
- the class remarks are updated.

## Files/modules touched

- Created: `docs/done/BUG-B555-PHASE01.md`
- Modified:
  - `src/Enigma.TextEditor.Desktop/Views/VimEditorBehavior.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/HelpCatalog.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/VimPointerViewTests.cs`
  - `docs/roadmap.md`, `docs/plan/BUG-B555.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Release rule | Any non-empty selection is adopted, whatever the click count; an empty one places the caret | One rule covers the drag, Shift+click, double-click and margin; the old `clicks == 1 && !Shift` guard was the gap |
| Line numbers on press | Recognised through `FindAncestorOfType<LineNumberMargin>`; the press is not adopted on press, only on release | The margin extends the selection until release |
| Linewise from the margin | `linewise && CoversWholeLines(segment)`, as for the triple-click | A margin selection ending on a last line without a line break is still whole lines |

## Deviations & follow-ups

- **Deviation from the plan:** steps 1–2 named `AdoptPointerSelection(1)` and `IsOnTextOrLineNumbers`. The build uses
  a `linewise` flag and a separate `IsOnLineNumbers`, which reads more clearly. The behaviour is as planned.
- **Follow-up:** a press in the margin's empty gap, between line numbers drawn without a background, reaches the text
  area. The text area places the caret at the line's start and nothing is adopted, so the mode stays normal. This is
  unchanged.
- **Follow-up (plan *Out of scope*):** block visual mode and adopting Alt+drag selections.

## Documentation sweep

- **Edited:** the key bindings help (`HelpCatalog`, Visual mode section) has a new row: "Drag, Shift+click — Select in
  visual mode; on the line numbers, whole lines".
- **Checked, nothing made untrue:**
  - `README.md`: the 1.17 passage is release history;
  - `RELEASENOTES.md`;
  - `docs/RELEASE.md`.

## Build/test evidence

- Baseline: see `docs/done/FEATURE-C6A8-PHASE01.md`.
- `dotnet build Enigma.TextEditor.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.TextEditor.slnx`: 3525 total, 3523 passed, 0 failed, 2 skipped (the baseline's).
- After the help row: build 0 warnings; `*Help*` 18/18 passed.
- Tests added (9, `VimPointerViewTests`):
  - a drag goes to VISUAL and `d` deletes it;
  - a backward drag puts the caret first and `y` yanks it;
  - Shift+click goes to VISUAL from the caret;
  - a drag in V-LINE replaces the selection charwise;
  - a margin click gives V-LINE of that line;
  - a margin drag gives V-LINE of three lines;
  - an Alt+drag block is left alone in NORMAL;
  - a drag in insert mode stays INSERT;
  - with vim off, the drag selects as before.
- Fix cycles used: 0 of 3. During the first implementation the tests' pointer positions were adjusted (character
  edges; the margin's drawn digit). No product fix was needed.
