# CODE-REVIEW-5594 — [Low] Raw exception messages shown

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-5594-failure-wording`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **EXC-02** (Low) of `docs/review/2026-12-31-solution.md`: raw exception messages are shown to the user.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs:401`
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs:489`
  - `src/Enigma.TextEditor.Desktop/Services/DiskChangeWatcher.cs:279`
  - `src/Enigma.TextEditor.Desktop/Services/SettingsWriter.cs:64`
  - `src/Enigma.TextEditor.Desktop/ViewModels/FileExplorerViewModel.cs:439`
  - `src/Enigma.TextEditor.Desktop/ViewModels/EditorTabViewModel.cs:116`
  - `src/Enigma.TextEditor.Desktop/ViewModels/WorkspaceViewModel.cs:902`
- **Consequence:** carried over from the review of 2026-11-19 and grown since. The framework's sentences repeat the full path and name no way out; and a save refused because another program has the file open does not get the explanation a read gets.
- **Rule:** review-standards `reference/exceptions.md` §UI command handlers.

## Steps

The fix: one place that turns the handled failures into the editor's own words: access denied, in use, not found, disk full, name too long; the framework's text only for the rest.

1. A stateless `FileFailure` helper in Desktop with the wording, taking over `DocumentService.Describe` and its lock test.
2. Use it at each location that reports a file failure.
3. Tests per kind of failure; adapt the tests that pin the old sentences.

## Acceptance criteria

- No location above shows a framework message for a failure in the list.
- An unknown failure still shows its own message.
- The log keeps the exception.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Translating the interface.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
