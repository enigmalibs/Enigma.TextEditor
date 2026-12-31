# CODE-REVIEW-65AC — [High] Restored text overwrites a file

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-65ac-restored-text-stamp`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **COR-03** (High) of `docs/review/2026-12-31-solution.md`: restored unsaved text is saved over a file changed while the editor was closed, without asking.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs:364`
  - `src/Enigma.TextEditor.Core/Sessions/SessionDocument.cs:34`
- **Consequence:** the editor asks before it saves over a file another program changed, by comparing the file's stamp. The session does not keep the stamp, so after a restart the first save replaces the other program's version silently. Reproduced with a test.
- **Rule:** FEATURE-594A PHASE05 (a save over a change asks first).

## Steps

The fix: keep the stamp in the session as an optional field and give it back to the restored buffer.

1. `SessionDocument`: an optional disk stamp, written for a buffer with unsaved changes that has one.
2. `DocumentService.RestoreUnsaved` hands it to the buffer; the watcher then marks a file changed meanwhile, as it does while the editor runs.
3. Check that a session without the field, and one read by 1.25, still load.
4. Tests: the round trip, and the question after a restart.

## Acceptance criteria

- After a restart, saving restored text over a file changed meanwhile asks first.
- Over a file that did not change, it does not ask.
- A session written by 1.25 still restores.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- A new session format version.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where the stamp is kept | An optional field of the session's document, format version 2 kept | 1.25 and 1.26 read each other's sessions | A version 3; comparing the text with the file at the restore |
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
