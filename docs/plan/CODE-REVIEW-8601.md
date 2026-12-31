# CODE-REVIEW-8601 — [Low] Static file I/O not documented

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-8601-static-io-exception`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **SOLID-01** (Low) of `docs/review/2026-12-31-solution.md`: divergence: file I/O lives in static classes, and nothing says it is meant to.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Core/Documents/DocumentFile.cs:28`
  - `src/Enigma.TextEditor.Core/Files/FileOperations.cs:27`
  - `src/Enigma.TextEditor.Core/Files/DirectoryLister.cs:26`
  - `src/Enigma.TextEditor.Core/Sessions/SessionFile.cs:36`
  - `src/Enigma.TextEditor.Core/Instances/ActiveInstanceFile.cs:15`
  - `src/Enigma.TextEditor.Core/Enigma.TextEditor.Core.csproj:3`
- **Consequence:** carried over from the review of 2026-11-19 (SOLID-04). It is applied consistently and the tests use real folders, so it costs nothing today, but the next reader meets it as a mistake.
- **Rule:** dotnet-di-design *Reusable, DI-friendly class design*; review-standards *Severities* (consistent divergence).

## Steps

The fix: keep it, and state it as the documented exception in the Core project file, beside the other deviations.

1. A comment in `Enigma.TextEditor.Core.csproj` naming the exception, its reason and its limit (what must be substituted goes behind an interface, as `ITrashService` does).

## Acceptance criteria

- The exception and its limit are written where the project's other deviations are.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Interfaces over the static classes: nothing needs to substitute them.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Document it or put interfaces in | Document it | The review of 2026-11-19 recommended it, and nothing needs a substitute | Interfaces over five classes |
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
