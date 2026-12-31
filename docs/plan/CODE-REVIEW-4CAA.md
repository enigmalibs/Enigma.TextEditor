# CODE-REVIEW-4CAA — [Low] N% overflows on large counts

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-4caa-percent-overflow`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **COR-07** (Low) of `docs/review/2026-12-31-solution.md`: `N%` overflows with a large count in a long file.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Core/Vim/VimRanges.cs:180`
- **Consequence:** `percent * LineCount` is an `int` product: `99999%` in a file of 30,000 lines goes negative and lands on the first line instead of the last.
- **Rule:** review-standards *Severities* (a wrong result on rare input).

## Steps

The fix: multiply as `long`.

1. Compute in `long` and clamp as today.
2. Test the largest count on a long buffer.

## Acceptance criteria

- A count over 100 goes to the last line, whatever its size.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Vim's refusal of counts over 100.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
