# CODE-REVIEW-E1AE — [Low] Stray doc comment in HexRowBlock

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-e1ae-stray-doc-comment`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **STYLE-02** (Low) of `docs/review/2026-12-31-solution.md`: a stray `<inheritdoc />` in front of a method that inherits nothing.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Desktop/Views/HexRowBlock.cs:139`
- **Consequence:** left over from a move: `ByteAt` carries two documentation comments, and the first is wrong.
- **Rule:** review-standards `reference/style.md` §Dead code.

## Steps

The fix: remove the line.

1. Remove it, and search the solution for the same pair of lines.

## Acceptance criteria

- No `<inheritdoc />` is followed by a `<summary>` in the solution.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Other comments.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
