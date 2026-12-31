# CODE-REVIEW-304B — [Low] Size in too-large message is off

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-304b-too-large-message`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **COR-08** (Low) of `docs/review/2026-12-31-solution.md`: the too-large message can contradict itself.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Core/Documents/FileTooLargeException.cs:22`
- **Consequence:** both sizes are cut to whole megabytes, so a file just over the limit is refused with *is 32 MB. The editor opens text files up to 32 MB*.
- **Rule:** review-standards `reference/exceptions.md` §Throwing (a message that explains).

## Steps

The fix: show the file's size with one decimal, rounded up.

1. Format the size so that it is always above the limit it is compared with.
2. Test one byte over the limit.

## Acceptance criteria

- One byte over the limit is not shown as the limit itself.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- The limit.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
