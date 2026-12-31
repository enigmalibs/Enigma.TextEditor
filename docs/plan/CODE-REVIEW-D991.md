# CODE-REVIEW-D991 — [High] Close during start loses session

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-d991-close-during-start`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **ASYNC-01** (High) of `docs/review/2026-12-31-solution.md`: closing the window while the session is still coming back overwrites it.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Desktop/Services/EditorLifecycle.cs:149`
  - `src/Enigma.TextEditor.Desktop/Services/EditorLifecycle.cs:156`
  - `src/Enigma.TextEditor.Desktop/Views/MainWindow.axaml.cs:303`
- **Consequence:** `StartAsync` promises that a start which failed half way leaves the session as it was, but the close writes whatever is on screen. Closing during the welcome dialog, a slow network file or a failed start replaces the session by a partial one, and deletes the unsaved texts it does not name. Reproduced with a test.
- **Rule:** dotnet-async *General rules*; the contract in `EditorLifecycle.StartAsync`'s own remarks.

## Steps

The fix: keep a flag that is set once the restore has gone through; until then a close writes nothing and leaves the session on the disk as it is.

1. `EditorLifecycle`: a private flag set when the session (or its absence) has been restored in full.
2. `KeepSessionOnClose` and `SaveSession` return `false` without writing until then, so that a close asks only about buffers with unsaved changes.
3. Update the remarks. Tests: a close during the start, and after a start that threw.

## Acceptance criteria

- A close while `StartAsync` runs leaves the session file and every unsaved text as they were.
- The same after a start that threw.
- A close after the start keeps the session as before.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Making the start itself faster.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What a close during the start does | Writes nothing | The session on the disk is complete; what is on screen is not | Waiting for the start to end before closing; merging both states |
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
