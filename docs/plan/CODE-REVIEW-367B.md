# CODE-REVIEW-367B — [Medium] Tab scroll position is lost

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-367b-tab-scroll-position`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **COR-05** (Medium) of `docs/review/2026-12-31-solution.md`: going back to a tab shows the top of its file.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Desktop/Views/EditorPaneView.axaml.cs:678`
  - `src/Enigma.TextEditor.Desktop/Views/EditorPaneView.axaml.cs:679`
- **Consequence:** the known issue of 1.25.0: `ScrollToVerticalOffset` moves nothing in AvaloniaEdit 12.0, so each switch of tabs, and each restart, loses the reading position, and a tab that followed the end of a log stops following. Reproduced with a test: recorded 2000, shown at 0.
- **Rule:** review-standards *Severities* (behaviour, limited to a view position).

## Steps

The fix: set the offset on the editor's own scroll viewer, as the minimap already does.

1. Restore through `_scroll.Offset`, with the two offsets read before the document is swapped so that the swap cannot overwrite them.
2. Tests: a tab switch, both directions of scrolling, a restart, and a tab that follows its end.

## Acceptance criteria

- A tab shown again is at the offset it was left at, vertically and horizontally.
- The same after a restart.
- A tab left at the end of its file goes on following it.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Keeping the position across a change of the font size.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which scroll API | The offset of the editor's scroll viewer | The minimap already moves the view that way, and it works | Waiting for a fix in AvaloniaEdit, which has no newer release |
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
