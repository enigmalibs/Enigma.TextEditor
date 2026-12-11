# BUG-5FB9-PHASE01 — Own the TextMate wiring

**Item:** BUG-5FB9 — Colours missing after open or scroll
**Branch:** `bugfix/bug-5fb9-phase01-own-textmate`
**Run:** feature/2026-12-11-paths-vim-mouse-colours

## Summary

`EditorAppearance` no longer calls AvaloniaEdit.TextMate's `InstallTextMate`. It wires the pieces itself:

- **Per editor:** one `Registry` over `RegistryOptions(theme)`.
- **Per document and grammar:** a `TextEditorModel`, a `TMModel` and a `TextMateColoringTransformer` on the text view.
  - They are built together and torn down together in one `Rebuild()`.
  - `Rebuild()` runs from `SetLanguage` and from the editor's own `DocumentChanged`, and skips when it is already
    built for that document and scope.
  - Plain Text, no document, or an unknown scope builds nothing.
- **Theme switch:** registry theme, transformer theme, re-tokenize from line 0, then redraw.
- **Dispose:** unsubscribes, stops the tokenizer and takes the transformer off the view.
- The public API is unchanged.

**Root cause of the "markdown stays plain" report, found at build time and fixed here:**

- TextMateSharp's tokenizer worker (`TMModel+TokenizerThread.ThreadWorker`) checks `IGrammar.IsCompiling`. When it
  finds the grammar being compiled by another model's worker, it does `Reset()` + `WaitOne()` on its own event.
- Nothing sets that event again until the next edit (`InvalidateLine`).
- One editor shares a grammar instance between its successive models. Two models created in quick succession on a
  grammar that is not yet compiled therefore leave the second one waiting, and its document stays plain.
- This matches the report:
  - newly typed text was coloured, because the edit wakes the worker;
  - only a split fixed it, because the split built a new model after the grammar was compiled.
- With the library's wiring, opening a file made two models (the language applied to the outgoing document's model,
  then a new one for the incoming document), which hit the race.
- **The fix:** each scope's grammar is compiled once, on the thread pool (`TokenizeLine("")`), before any model gets
  it. A rebuild waits for it, guarded by a generation number, and the document shows plain meanwhile.

## Files/modules touched

- Created: `docs/done/BUG-5FB9-PHASE01.md`
- Modified:
  - `src/Enigma.TextEditor.Desktop/Views/EditorAppearance.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/EditorAppearanceTests.cs`
  - `docs/roadmap.md`, `docs/plan/BUG-5FB9.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Plain Text | No model and no transformer (removed from the view) | `SetModel(document, null)` is not safe in the transformer: it forwards the grammar to the model |
| Build order | theme → `SetModel` → listener → view → `SetGrammar` last | The grammar starts the worker, so everything it reports to must already be in place |
| Compile race | Compile each grammar once on the thread pool, before any model gets it | Only public API (`TokenizeLine`). A model never meets a grammar mid-compile. No UI-thread stall |
| Stale compile completion | Generation counter; nothing is built after a newer rebuild or Dispose | A quick tab switch must not wire the older document |

## Deviations & follow-ups

- **Deviation:** PHASE01 was planned as wiring parity. It also fixes the compile race, because the phase's own swap
  test exposed it as the root cause of the markdown report. The stale-range redraw race is left to PHASE02 as
  planned.
- **Follow-up:** report both TextMateSharp/AvaloniaEdit.TextMate races upstream (plan *Out of scope*).

## Documentation sweep

- Checked, nothing made untrue: `README.md`, the key bindings help, `RELEASENOTES.md`, `docs/RELEASE.md`. No
  user-visible text names the TextMate wiring.
- Edited: none.

## Build/test evidence

- Baseline: see `docs/done/FEATURE-C6A8-PHASE01.md`.
- `dotnet build Enigma.TextEditor.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.TextEditor.slnx`: 3538 total, 3536 passed, 0 failed, 2 skipped (the baseline's).
- `*EditorAppearanceTests` 12/12, three runs in a row.
- Tests added (7, `EditorAppearanceTests`):
  - a C# document is coloured;
  - Plain Text takes the colours (and the transformer) away, and C# brings them back;
  - a document swapped in with markdown is coloured;
  - a same-language swap while the grammar is new is coloured;
  - two markdown documents opened in turn are both coloured;
  - a variant switch recolours the keywords;
  - Dispose takes the colouring off.
- With the pre-compile removed, `TwoDocumentsOpenedInTurn_…` failed (10 s timeout, plain), so it detects the race.
- Fix cycles used: 0 of 3. The race was found and fixed before the first full run.
