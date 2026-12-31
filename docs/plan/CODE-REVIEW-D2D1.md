# CODE-REVIEW-D2D1 — [Medium] Timed-out pattern stays drawn

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-d2d1-timed-out-pattern`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **PERF-02** (Medium) of `docs/review/2026-12-31-solution.md`: a pattern that times out stays highlighted and blocks each repaint.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Core/Vim/VimSearchMotion.cs:144`
  - `src/Enigma.TextEditor.Desktop/Views/SearchHighlightRenderer.cs:115`
- **Consequence:** the pattern is set as the highlight before it is searched with. After *Match timed out*, each repaint runs it over the visible text again and can block for the same second, so each keystroke and each scroll stalls until `:noh`.
- **Rule:** review-standards `reference/performance.md` §Startup and UI.

## Steps

The fix: let go of the highlight when its pattern times out, in the search and in the drawing.

1. `VimSearchMotion`: on a timeout, hide the highlight as `:noh` does.
2. `SearchHighlightRenderer`: remember a pattern that timed out and do not run it again.
3. Tests for both, with a pattern that backtracks.

## Acceptance criteria

- After a timed-out search, a repaint does not run the pattern.
- A pattern that times out while drawing runs once.
- The next good search highlights as before.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Another regular-expression engine.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What happens to the pattern | It is hidden, as `:noh` hides it, and `n` still knows it | The user can still correct or repeat the search | Forgetting the search altogether |
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
