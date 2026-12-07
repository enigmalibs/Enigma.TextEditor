# BUG-E8C8-PHASE01 — Ctrl+A key enters visual line mode

**Item:** BUG-E8C8 — Ctrl+A enters visual line mode
**Branch:** `bugfix/bug-e8c8-phase01-ctrl-a-key`
**Run:** bugfix/2026-12-07-ctrl-a-visual-line

## Summary

With Vim on, `Ctrl+A` in normal mode used to leave the engine in NORMAL. The engine turned the key down and
AvaloniaEdit's own select all ran, so `c` then waited for a motion instead of changing the selection.

The engine now takes `Ctrl+A`, either case, without Alt, in the command modes. It drops anything half typed and
selects the whole buffer as `ggVG` does (`VimEngine.SelectWholeBuffer`):

- the anchor on the first line's first non-blank and the caret on the last line's first non-blank;
- `VimMode.VisualLine`, which the status bar shows as `V-LINE`;
- the selection shown on the editor.

`Ctrl+A` then `c` empties the document and enters insert mode. `d` and `y` act on every line, linewise. From a visual
mode, the key selects the whole document instead. Unchanged:

- insert mode and an open `:` / `/` line turn the key down, and the editor's select all runs, as before;
- with Vim off, the key is the editor's select all;
- read-only documents and the hex view.

A recording takes it down as `<C-a>`. The Help lists `Ctrl+A` under *Visual mode*. The view needed no code change:
a key the engine takes is marked handled, so AvaloniaEdit never sees it. Its remarks now say so.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Vim/VimEngine.cs`
  - `src/Enigma.TextEditor.Desktop/Views/VimEditorBehavior.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/HelpCatalog.cs`
  - `docs/roadmap.md`, `docs/plan/BUG-E8C8.md`
- Created:
  - `tests/Enigma.TextEditor.Core.UnitTests/Vim/VimSelectAllTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/VimSelectAllViewTests.cs`
  - `docs/done/BUG-E8C8-PHASE01.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where in `Dispatch` | In the branch for keys held with Control or Alt, after the undo keys and before redo | Insert mode, the command line and a pending `Ctrl+W` are dealt with before that branch, so they keep turning the key down |
| `Ctrl+Shift+A` | The same key | The view builds Control keys as a lowercase letter with Shift beside it. Shift changes nothing about the undo keys or the scroll commands either |
| The register after `<C-a>d` | Every line, linewise, without a final line break | The engine's existing convention for a linewise register |
| Window-test file | A new `VimSelectAllViewTests`, which PHASE02 extends with the menus | Keeps `VimEditingTests` from growing another theme |

## Deviations & follow-ups

- No deviation from the plan.
- **A transient hang:** the first full `dotnet test --solution` after the change stopped making progress in the
  Desktop test host and was stopped after 10 minutes. The Desktop test executable, run on its own, then finished in
  29 s: 805 tests, only the baseline failure. A second `dotnet test --solution` finished normally. It was not
  reproduced, and no test of this dev waits on anything that could stall.
- Pre-existing, from the run's baseline:
  - failed: `HexMouseSelectionTests.APressPastTheLastByteOfAShortRow_SelectsItsLastByte`;
  - skipped: `DocumentFileAtomicWriteTests.AHiddenFile_StaysHidden_AndKeepsItsCreationTime`, a Windows-only test.
- Fix cycles used: 0 of 3. One test expectation was corrected before the first full run: the register text has no
  final line break.

## Documentation sweep

- Edited: the Help (`HelpCatalog`, *Visual mode*) gets `Ctrl+A — Select the whole file, as ggVG does`.
- Checked and left as they are:
  - `README.md`, whose Vim paragraph names no Control key that changed;
  - `src/Enigma.TextEditor.Core/Vim/README.md`, which is about provenance.
- The release notes are FEATURE-BA57's.

## Build/test evidence

- **Run baseline** (run branch `bugfix/2026-12-07-ctrl-a-visual-line` @ `c916129`, before the first dev branch, SDK
  10.0.103):
  - `dotnet build Enigma.TextEditor.slnx -c Release --no-incremental`: 0 warnings, 0 errors;
  - `dotnet test --solution Enigma.TextEditor.slnx -c Release`: 3436 tests, 3434 passed, 1 failed
    (`HexMouseSelectionTests.APressPastTheLastByteOfAShortRow_SelectsItsLastByte`), 1 skipped
    (`DocumentFileAtomicWriteTests.AHiddenFile_StaysHidden_AndKeepsItsCreationTime`).
- **This dev:**
  - `dotnet build Enigma.TextEditor.slnx -c Release --no-incremental`: 0 warnings, 0 errors;
  - `dotnet test --solution Enigma.TextEditor.slnx -c Release`: 3459 tests, 3457 passed, 1 failed, 1 skipped (the
    baseline's).
- Tests added (23):
  - `VimSelectAllTests` (18 cases):
    - normal mode, and Shift;
    - `c`, `d`, `y` after the key;
    - from `v`, `V`, `Vk`;
    - dropping `d`, `3`, `"a`, `g`;
    - an empty buffer, and a buffer ending with a line break;
    - insert mode and an open `:` line turning the key down;
    - `gv`;
    - recording and replaying.
  - `VimSelectAllViewTests` (5, through the headless window):
    - `V-LINE` over the whole document;
    - `c` then typing;
    - from `VISUAL`;
    - insert mode;
    - Vim off.
