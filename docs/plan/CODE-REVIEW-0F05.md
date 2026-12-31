# CODE-REVIEW-0F05 — [Low] Heavy work on UI thread at start

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-0f05-lazy-startup-work`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **PERF-03** (Low) of `docs/review/2026-12-31-solution.md`: one-off heavy work on the UI thread.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Desktop/Services/LanguageCatalog.cs:27`
  - `src/Enigma.TextEditor.Desktop/ViewModels/PreferencesViewModel.cs:249`
- **Consequence:** carried over from the review of 2026-11-19: the font list measures two letters in every installed family inside a bound property, which pauses the settings page the first time (759 faces on this machine); the grammar index is read before the window is shown.
- **Rule:** review-standards `reference/performance.md` §Startup and UI.

## Steps

The fix: measure both; build the font list away from the UI thread and publish it; defer the catalog only if the measurement says so.

1. Measure both and write the figures in the completion record.
2. `PreferencesViewModel.Fonts`: start with the default and the saved face, then the full list once it is built.
3. Tests: the list arrives, and the selected face stays selected.

## Acceptance criteria

- Opening the settings page does not measure fonts on the UI thread.
- The catalog's cost is recorded, and deferred if it is worth it.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Caching the list on the disk.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Whether to defer the language catalog | Decided by a measurement in the build | The earlier review asked for one first | Deferring it unmeasured |
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
