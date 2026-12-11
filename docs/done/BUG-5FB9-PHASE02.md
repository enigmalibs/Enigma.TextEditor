# BUG-5FB9-PHASE02 — Redraw tokens that land on screen

**Item:** BUG-5FB9 — Colours missing after open or scroll
**Branch:** `bugfix/bug-5fb9-phase02-redraw-on-screen`
**Run:** feature/2026-12-11-paths-vim-mouse-colours

## Summary

`EditorAppearance` is now the tokenizer model's listener (`IModelTokensChangedListener`). The library's colouring
transformer only paints.

The library's own listener posts a redraw that captures, at event time, a visible range it cached at the last
`VisualLinesChanged`. After a swap or a scroll that range can be the old one, and lines drawn before their tokens
existed stay plain.

The new listener:
- records the changed lines, and the model they came from, under a lock (it is called from the tokenizer's thread);
- posts one coalesced redraw to the UI thread;
- when the redraw runs, it repaints the recorded lines that are on screen at that moment;
- ignores events from a model since replaced, after `Dispose`, or while the visual lines are being rebuilt (the
  rebuild reads the current tokens).

## Files/modules touched

- Created: `docs/done/BUG-5FB9-PHASE02.md`
- Modified:
  - `src/Enigma.TextEditor.Desktop/Views/EditorAppearance.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/EditorAppearanceTests.cs`
  - `docs/roadmap.md`, `docs/plan/BUG-5FB9.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Who listens | `EditorAppearance` itself; each event names its model (`e.Model`), checked against the current one on the UI thread | No per-build listener object is needed; stale events are dropped |
| Coalescing | One pending redraw at a time, covering the union of the ranges that arrived | The tokenizer emits in batches; one repaint per UI turn |
| Visible lines ahead of the tokenizer | Not forced from here (the plan's step 2 is dropped) | See *Deviations* |

## Deviations & follow-ups

- **Deviation: plan step 2 is dropped.** The plan had `TMModel.ForceTokenization` run on the visible range from the UI
  thread whenever that range changed.
  - Built and tested, it made a far scroll done before the grammar's first tokenization leave every line on screen
    with a single `source.cs` token. Those lines were marked up to date, and the background tokenizer never revisited
    them: they stayed plain for good.
  - With the step disabled, the same tests passed 3 runs out of 3, so it was removed.
  - A line drawn before its tokens existed is still repainted when they arrive, whatever was on screen in between.
  - AvaloniaEdit.TextMate's `TextEditorModel` still tokenizes the visible lines after a scroll, at idle priority, and
    those events now go through this listener.
- **Test limitation:** with the library's transformer put back as the listener (a mutation check), the tests still
  pass. Headless timing does not reproduce the stale-range race, and PHASE01's fresh transformer per build plus its
  explicit redraw already narrows that window. The new listener removes the dependence on timing; the remarks
  explain why.
- **Follow-up:** the forced-tokenization hazard probably also affects the library's own `TokenizeViewPort`, and may be
  what is left of "colours wrong while scrolling" in large files. Report it upstream (plan *Out of scope*).
  Replacing `TextEditorModel` with an app-owned line list would remove it, at the cost of mirroring the library's
  line bookkeeping.

## Documentation sweep

- Checked, nothing made untrue: `README.md`, the key bindings help, `RELEASENOTES.md`, `docs/RELEASE.md`.
- Edited: none.

## Build/test evidence

- Baseline: see `docs/done/FEATURE-C6A8-PHASE01.md`.
- `dotnet build Enigma.TextEditor.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.TextEditor.slnx`: 3544 total, 3542 passed, 0 failed, 2 skipped (the baseline's).
- `*EditorAppearanceTests` 18/18, three runs in a row.
- Tests added (6, `EditorAppearanceTests`):
  - a far scroll in a 4000-line document colours every line on screen;
  - scrolling up and down to six places keeps every line on screen coloured;
  - a markdown document swapped in at the top after a far scroll is coloured on screen;
  - once coloured, the view goes quiet (no redraw loop);
  - Plain Text scrolled far is neither coloured nor redrawn;
  - token events from a model the appearance did not build, and after `Dispose`, are ignored.
- Fix cycles used: 0 of 3. The forced tokenization was dropped while implementing, before the first full run.
