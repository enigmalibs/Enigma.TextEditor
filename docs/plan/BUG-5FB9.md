# BUG-5FB9 — Colours missing after open or scroll

**Status:** IN PROGRESS
**Type:** BUG
**Branch (PHASE01):** `bugfix/bug-5fb9-phase01-own-textmate`
**Branch (PHASE02):** `bugfix/bug-5fb9-phase02-redraw-on-screen`
**Run:** feature/2026-12-11-paths-vim-mouse-colours

## Objective

Every line on screen carries its language's colours once the UI is idle — after a file is opened (double-click,
drag-and-drop, File → Open, the explorer), after a tab switch, after a language change and after any scroll.

Reported: a markdown file opened with no colour at all; only new text got coloured; only splitting the tab off into
another pane recoloured it. And colours going wrong while scrolling up and down (the subject of the quarantined
BUG-4A17, which this item supersedes).

## Context & constraints

- `Views/EditorAppearance.cs` installs AvaloniaEdit.TextMate per pane (`editor.InstallTextMate(registry, …)`), and
  `SetLanguage` calls `Installation.SetGrammar(scope)`. One editor control serves every tab: a tab switch swaps
  `Editor.Document`, and the installation builds a new `TextEditorModel` + `TMModel` on `DocumentChanged`.
- Read from the 12.0.0 assemblies' public surface (reflection) and the library's known design:
  - `TextMateColoringTransformer.TransformLine` paints a line from `TMModel.GetLineTokens`; a line with no tokens yet
    is drawn plain, and stays so until its visual line is rebuilt.
  - Tokens are computed on a background thread; `TMModel` raises `ModelTokensChanged` from it. The transformer's
    handler filters the changed lines against a **cached** visible range (`_firstVisibleLineIndex` /
    `_lastVisibleLineIndex`, updated only on `TextView.VisualLinesChanged`) and posts a redraw whose closure
    **captures that cached range at event time**. After `SetModel` (a document swap) the cache still describes the
    *previous* document's viewport, so the redraw is clamped to the wrong lines — or none — and the new document's
    visible lines, built before their tokens existed, stay plain. Splitting the tab off builds a new pane, a new
    installation and a fresh cache: hence "only a split fixes it". New text is coloured because an edit re-tokenizes
    lines that are visible by the then-current cache.
  - On a scroll, `TextEditorModel` posts a forced tokenization of `TextView.VisualLines` — which may still be the lines
    from before the scroll — and token events can again be filtered against the old range.
  - `AbstractLineList.ForceTokenization` is **protected** (BUG-4A17's plan relied on it being public). `TMModel` itself
    has public `ForceTokenization(start, end)`, `GetLineTokens`, `AddModelTokensChangedListener`; but the installation
    keeps its `TMModel` private.
  - Every piece is public: `Registry(IRegistryOptions)`, `LoadGrammar`, `SetTheme`/`GetTheme`,
    `TextEditorModel(TextView, TextDocument, Action<Exception>)`, `TMModel(IModelLines)`,
    `TextMateColoringTransformer(TextView, Action<Exception>)` with `SetModel`/`SetGrammar`/`SetTheme`.
- `EditorPaneView` applies the language in its own `DocumentChanged` handler, which runs *before* the installation's
  (subscribed later, in `OnLoaded`): the grammar is first set on the outgoing document's model.
- Tests: `Views/EditorAppearanceTests.cs` (headless editor in a window); `UiWait.UntilAsync` for conditions.

## Decisions

| Decision | Rationale |
|---|---|
| `EditorAppearance` owns the TextMate wiring (registry, theme, grammar, editor model, `TMModel`, the library's coloring transformer for painting) instead of `InstallTextMate` (PHASE01) | Only the owner of the `TMModel` can listen to its token changes and force its tokenization; the painting stays the library's |
| One model per (document, grammar): rebuilt on a document swap and on a grammar change, in one code path; Plain Text has no model | Deterministic order — no grammar set on an outgoing document; no reliance on the library's `SetGrammar` reset semantics |
| The transformer is **not** the token listener; `EditorAppearance` is (PHASE02): each change posts one coalesced UI-thread redraw of the changed lines that are visual lines **when the redraw runs** | Removes the stale-range race at its root |
| After a swap, a grammar change, or a change of the visible range, once the visual lines exist (Background priority): force-tokenize the visible range and redraw the visible lines that were built without tokens | Lines on screen never wait for the background thread to reach them, and nothing loops: a rebuilt line has its tokens |
| Keep the public surface of `EditorAppearance` (`SetLanguage`, `Apply`, `ScopeName`, `Dispose`, failure handler) | `EditorPaneView` and its tests are unchanged callers |
| Fallback if a piece turns out unusable from outside the library: keep `InstallTextMate` and add the PHASE02 self-healing pass over `Installation.EditorModel.Get(i).Tokens` with `InvalidateViewPortLines()` | Same guarantee with less control; recorded as a deviation if taken |

## PHASE01 — Own the TextMate wiring

**Status:** DONE

### Steps

1. `EditorAppearance`: replace `InstallTextMate` with its own wiring — `Registry` over `RegistryOptions(theme)`, a
   `TextMateColoringTransformer` added to `TextView.LineTransformers` (removed on `Dispose`), and per document a
   `TextEditorModel` + `TMModel` with the grammar (none for Plain Text), handed to the transformer (`SetModel`) and
   registered as its listener (parity with today; PHASE02 replaces the listener).
2. Follow `Editor.DocumentChanged` itself; `SetLanguage` and a swap both go through one `Rebuild()`; the old model is
   disposed (thread stopped, listener removed) before the new one starts; a null document builds nothing.
3. Theme switch: `registry.SetTheme(LoadTheme(name))` + `transformer.SetTheme(registry.GetTheme())` + redraw.
4. Failures keep going to the failure handler (documentless ones still filtered).
5. Tests: the existing ones green; a C# document is coloured once idle; switching it to Plain Text takes the colours
   away and back to C# brings them; a swap to a markdown document colours it; `Dispose` removes the transformer.

### Acceptance criteria

- Behaviour as before for opening, switching, theme and language changes; no `InstallTextMate` left.
- Zero warnings, whole suite green.

## PHASE02 — Redraw tokens that land on screen

**Status:** TODO

### Steps

1. `EditorAppearance` implements `IModelTokensChangedListener` (the transformer no longer listens): it records the
   changed line range (thread-safe) and posts one redraw at a time; the redraw intersects the range with
   `TextView.VisualLines` as they are then, and calls `TextView.Redraw(segment)` for the lines that intersect.
2. Follow `TextView.VisualLinesChanged`: when the visible range differs from the last one checked (or after a rebuild),
   post at Background priority: `TMModel.ForceTokenization(first, last)`, then redraw the visible lines that were built
   without tokens (the transformer paints nothing for them). Ignore events from a model that is no longer current.
3. Remarks explaining the library's race and why the app owns the listener.
4. Tests (headless, waiting on conditions): open a C# document scrolled far down, swap to a markdown document at the top
   → every visible line containing markup is coloured; a long C# document scrolled far in one step → every visible
   line with a keyword coloured; scroll up and down repeatedly → still coloured; a redraw does not schedule another
   (no loop: the count of `VisualLinesChanged` settles); Plain Text never redraws; a disposed appearance ignores late
   token events.
5. Roadmap: BUG-4A17 is abandoned in the planning commit as superseded by this item.

### Acceptance criteria

- After opening, swapping, changing language or scrolling, every visible line is coloured once the UI is idle.
- No redraw loop; Plain Text untouched; late events from a replaced model ignored.
- Zero warnings, whole suite green.

## Out of scope

- Fixing or reporting the race in AvaloniaEdit.TextMate itself (follow-up: report upstream).
- Colouring performance for very large files beyond today's.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Fix site | App side, owning the TextMate wiring | The racy filter and the `TMModel` are private to the library | Fork/patch the package; reflection into private fields |
| Redraw rule | Changed ∩ visual lines at redraw time, plus a forced tokenization of the visible range when it changes | Deterministic; independent of event timing | Periodic timer; redraw the whole view on every scroll (BUG-4A17's design, unbuildable as planned) |
| Phasing | Wiring parity first, then the fix | Each reviewable on its own; a regression in the rewire shows before the behaviour change | One phase |
| BUG-4A17 | Abandoned, superseded by BUG-5FB9 | Same symptom, broader fix; its quarantined branch no longer exists | Leave it `IN PROGRESS` with a stale footnote |
| Type | BUG | Colours wrong after an ordinary action | FEATURE |
