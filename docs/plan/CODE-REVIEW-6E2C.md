# CODE-REVIEW-6E2C — [Medium] Counted search rescans the text

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-6e2c-counted-search`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **PERF-01** (Medium) of `docs/review/2026-12-31-solution.md`: a counted search reads the whole text once per step.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Core/Vim/VimSearchMotion.cs:168`
  - `src/Enigma.TextEditor.Core/Vim/VimSearch.cs:47`
- **Consequence:** `50n` copies the text and runs the pattern over all of it fifty times, on the UI thread: about 7 ms a step for 880 KB. Counts go up to 100,000, so a held digit freezes the window for minutes.
- **Rule:** review-standards `reference/performance.md` §Blocking and §Allocations.

## Steps

The fix: collect the matches once, then walk the count over them.

1. `VimSearch`: one pass that returns the match offsets, and a step over them with the same rules for the caret and the wrap.
2. `VimSearchMotion.Search` walks the count over that list.
3. Tests: counts, wraps and `nowrapscan` give what they gave; the pattern runs once whatever the count.

## Acceptance criteria

- The text is read once per search, whatever the count.
- The existing search tests pass unchanged.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Searching off the UI thread.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
