# CODE-REVIEW-EC35 — [Low] Failed moves leave stray files

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-ec35-failed-move-leftovers`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **EXC-04** (Low) of `docs/review/2026-12-31-solution.md`: a move that fails leaves its companion file behind.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Core/Files/LinuxTrashService.cs:193`
  - `src/Enigma.TextEditor.Core/Instances/ActiveInstanceFile.cs:42`
- **Consequence:** moving an entry to the trash writes its `.trashinfo` first and removes it only on an `IOException`: an access-denied failure leaves a record of a file that is not in the trash. The active-instance file leaves its temporary file in the same way.
- **Rule:** review-standards `reference/exceptions.md` §Catch blocks.

## Steps

The fix: clean up on `UnauthorizedAccessException` too, and delete the temporary file when its move fails.

1. `LinuxTrashService.MoveToHomeTrash`: the record is removed on both failures; the entry is still where it was, so the answer is `false`, as documented.
2. `ActiveInstanceFile.Write`: remove the temporary file on a failure, then let it propagate as today.
3. Tests for both, in temporary folders.

## Acceptance criteria

- After a refused move, no `.trashinfo` and no `.tmp` file is left.
- The callers see what they saw before.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Per-volume trash folders.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
