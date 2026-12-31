# CODE-REVIEW-E5AF — [Low] Manual backing field in first run

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-e5af-first-run-field`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **MVVM-01** (Low) of `docs/review/2026-12-31-solution.md`: a manually declared backing field in `FirstRunViewModel`.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Desktop/ViewModels/FirstRunViewModel.cs:35`
- **Consequence:** carried over from the review of 2026-11-19: the only observable property of the solution not written with `field`.
- **Rule:** communitytoolkit-mvvm *Observable properties*.

## Steps

The fix: use the `field` shape and start from the settings without applying the theme twice.

1. Rewrite `Theme` with `field`; keep the start free of a visible repaint, and adapt the tests that count applications.

## Acceptance criteria

- No manual backing field for an observable property is left.
- The first-run tests pass.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- The dialog's content.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
