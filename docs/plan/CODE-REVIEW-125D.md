# CODE-REVIEW-125D — [Low] Desktop file I/O not cancellable

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-125d-document-cancellation`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **ASYNC-03** (Low) of `docs/review/2026-12-31-solution.md`: divergence: no async API of the Desktop project takes a `CancellationToken`.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Desktop/Services/IDocumentService.cs:31`
  - `src/Enigma.TextEditor.Desktop/Services/IDocumentService.cs:92`
  - `src/Enigma.TextEditor.Desktop/Services/IDocumentService.cs:38`
- **Consequence:** carried over from the review of 2026-11-19. Core's file methods take a token that the Desktop services never give, so a read of a large or remote file cannot be abandoned.
- **Rule:** dotnet-async *CancellationToken*; review-standards *Severities* (consistent divergence).

## Steps

The fix: add an optional last token to the members of `IDocumentService` that read files, and pass it down. Dialog services stay the stated exception: a dialog is closed by its buttons. A save is not cancellable on purpose.

1. `IDocumentService`: the reading members take `CancellationToken cancellationToken = default` and pass it to Core.
2. State the exception for dialogs and saves on the interface.
3. Tests: a cancelled open adds no buffer and shows no error.

## Acceptance criteria

- Each reading member accepts a token and hands it to `DocumentFile`.
- A cancelled read leaves the registry as it was.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- A cancel button in the interface.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which members take a token | Those that read files | A save cut short, or a dialog cancelled from outside, helps no one | Every async member of the project |
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
