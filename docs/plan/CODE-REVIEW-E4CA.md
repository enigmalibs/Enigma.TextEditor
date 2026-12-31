# CODE-REVIEW-E4CA — [Low] Invalid paths escape the handlers

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-e4ca-invalid-path-handling`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **EXC-05** (Low) of `docs/review/2026-12-31-solution.md`: an invalid path is resolved outside the `try` that handles it.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs:90`
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs:157`
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs:241`
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs:280`
- **Consequence:** `IsFileFailure` lists the exceptions of an invalid path, but `Path.GetFullPath` runs before the `try`: such a path ends in the unexpected-error dialog instead of *This file could not be opened*.
- **Rule:** review-standards `reference/exceptions.md` §UI command handlers.

## Steps

The fix: resolve the path inside the handled part of each method.

1. Move the resolution under the existing handler in `OpenAsync`, `OpenHexAsync`, `SaveAsAsync` and `CreateForMissingFile`.
2. Test with a path that holds a null character.

## Acceptance criteria

- An invalid path gives the ordinary message, and no exception leaves the service.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Validating paths in the pickers.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
