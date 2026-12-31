# CODE-REVIEW-5B83 — [Low] Undisposed semaphore and token

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-5b83-dispose-singletons`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **EXC-03** (Low) of `docs/review/2026-12-31-solution.md`: a semaphore and a cancellation source on classes that are not disposable.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Desktop/ViewModels/FileExplorerViewModel.cs:48`
  - `src/Enigma.TextEditor.Desktop/Services/SettingsWriter.cs:19`
- **Consequence:** carried over from the review of 2026-11-19. Both are singletons, so it is one object each, but a folder listing in flight at the close is never cancelled.
- **Rule:** review-standards `reference/exceptions.md` §Disposal and `finally`.

## Steps

The fix: implement `IDisposable` on both; the container disposes its singletons.

1. `FileExplorerViewModel.Dispose` cancels and disposes the source; `SettingsWriter.Dispose` disposes the gate.
2. Tests: disposing cancels a listing; disposing twice is harmless; the container disposes both.

## Acceptance criteria

- Both classes are disposable and disposed with the host.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Other view models, which hold nothing disposable.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
