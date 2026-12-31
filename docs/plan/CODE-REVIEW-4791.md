# CODE-REVIEW-4791 — [Medium] Long file names cannot be saved

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-4791-long-file-names`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **COR-04** (Medium) of `docs/review/2026-12-31-solution.md`: a file with a long name can be opened but not saved.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Core/Documents/DocumentFile.cs:276`
- **Consequence:** the temporary file of an atomic save is named after the file plus 38 characters, so a name over 217 bytes passes the file system's 255-byte limit and every save fails with *path too long*. Reproduced with a test.
- **Rule:** review-standards `reference/exceptions.md`; the atomic write of CODE-REVIEW-0734 (EXC-01).

## Steps

The fix: give the temporary file a short name of its own, without the file's.

1. Name the temporary file from a GUID only, still hidden and in the same folder.
2. Test: a 250-byte name is saved, and no temporary file is left.

## Acceptance criteria

- A file whose name is 255 bytes long can be saved.
- A failed save still leaves no temporary file.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Paths over the system's limit for a whole path.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
