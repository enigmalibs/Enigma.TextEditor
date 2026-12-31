# CODE-REVIEW-88AA — [Medium] Reopen with encoding drops text

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-88aa-reopen-drops-text`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **COR-06** (Medium) of `docs/review/2026-12-31-solution.md`: reopening with another encoding drops what is typed while the file is read.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Desktop/ViewModels/ToolsViewModel.cs:189`
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs:308`
- **Consequence:** unsaved changes are asked about before the read, and the read is awaited: on a slow disk or a network share, what is typed meanwhile is replaced without a question, and the undo history is cleared with it.
- **Rule:** dotnet-async *UI-thread marshaling* (state checked before an await is stale after it).

## Steps

The fix: compare the buffer's version after the read with the one before it, and leave the buffer alone when it moved.

1. `ReopenWithEncodingAsync`: take the version before the read; when it moved, apply nothing and say so on the status line or in the result.
2. Test with an edit made during the read.

## Acceptance criteria

- Text typed during the read is still there, and the user is told the file was not reopened.
- Without an edit, the reopen works as before.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Locking the editor during a read.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What an edit during the read does | The buffer is left alone and the user is told | Nothing typed is ever lost; reopening again is one command | Asking a second time |
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
