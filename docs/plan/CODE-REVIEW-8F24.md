# CODE-REVIEW-8F24 — [Low] Autosave can forget a newer save

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-8f24-autosave-saved-state`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **ASYNC-02** (Low) of `docs/review/2026-12-31-solution.md`: an autosave that ends after a newer save records the older session as the saved one.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Desktop/Services/SessionAutosave.cs:147`
  - `src/Enigma.TextEditor.Desktop/Services/SessionAutosave.cs:180`
- **Consequence:** `SaveIfChangedAsync` sets `_saved` after its await, whatever `SaveNow` wrote meanwhile. If the window then goes back to that older state, the next tick sees no change and leaves the newer one on the disk.
- **Rule:** dotnet-async *UI-thread marshaling* (state checked before an await is stale after it).

## Steps

The fix: record a capture as saved only when no newer one was.

1. Compare the capture's number with the last one recorded before setting `_saved`.
2. Test with a write held back while `SaveNow` runs.

## Acceptance criteria

- After a late autosave, `_saved` is the newest capture written, and the next change is saved.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- The interval and the format.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
