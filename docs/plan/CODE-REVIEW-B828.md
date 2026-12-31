# CODE-REVIEW-B828 — [High] :w {file} overwrites unasked

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-b828-write-over-file`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **COR-01** (High) of `docs/review/2026-12-31-solution.md`: `:w {file}` replaces an existing file without asking.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Desktop/ViewModels/ExCommandHandler.cs:256`
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs:416`
  - `src/Enigma.TextEditor.Core/Vim/ExCommandParser.cs:56`
- **Consequence:** the comment on `MayOverwriteAsync` leaves another file than the buffer's own to the save picker, but `:w {file}` uses no picker: a mistyped name replaces that file's content at once. Vim refuses (E13). Reproduced with a test.
- **Rule:** review-standards *Severities* (a bug with user-visible impact); FEATURE-594A PHASE05, which set the rule for the buffer's own file.

## Steps

The fix: ask before a file that exists and is not the buffer's own is replaced by `:w {file}`, with the question the editor already asks over a file changed on disk.

1. Ask through `IConfirmationPrompt` on the path a command names; the save picker's path is not asked about again.
2. Correct the comment on `MayOverwriteAsync`; say it in the help entry when it fits.
3. Tests: an existing file, declined and accepted; a new file; the buffer's own name.

## Acceptance criteria

- `:w other.txt` over an existing file asks; declined, the file and the buffer's name are unchanged.
- A new name and the buffer's own name are written without this question.
- Save As with the picker asks nothing more.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- `:w!`, which stays refused as today.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Refuse as Vim does, or ask | Ask, with the editor's own question | The editor already asks before it saves over a change; one gesture answers it | E13 and a new `:w!` |
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
