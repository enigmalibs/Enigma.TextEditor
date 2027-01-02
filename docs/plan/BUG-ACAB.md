# BUG-ACAB — Tooltips cover title bar & rail items

**Status:** DONE
**Type:** BUG
**Run:** bugfix/2027-01-02-tooltip-placement

## Objective

The tooltip of a title bar button or of an entry of the navigation bar opens beside its item. Today it opens 20 px below the pointer, over the item and the next one, and takes the click meant for them.

Enigma.Avalonia.Desktop 1.7.0 fixes it: the editor moves from 1.6.0 to 1.7.0.

## Context & constraints

- The fix is in the library's themes for `NavigationItem` and `ShellTitleBarButton`: `ToolTip.Placement` and `ToolTip.VerticalOffset`. An entry's tooltip opens at its right, or above it in a horizontal bar; a button's opens under it. Without room there, it opens on the opposite side.
- The editor sets neither property, and has no theme of its own for these two controls: nothing here defeats the library's values.
- 1.7.0 changes no public member, no dependency and no minimum: Avalonia 12.1.4 or later, and the editor has 12.2.2.

## Steps

1. Tests in the editor's own window, seen to fail on 1.6.0.
2. `Directory.Packages.props`: 1.6.0 → 1.7.0, and its comment.

## Acceptance criteria

- With the tooltip of a title bar button open, it covers none of the three buttons.
- With the tooltip of an entry open, it covers neither entry, with the bar on each of its four sides.
- With a tooltip open, the first press on the next title bar button reaches it.
- The tests fail on 1.6.0 and pass on 1.7.0.
- No warning, and no failing test that the baseline does not have.

## Out of scope

- The tooltips of the status bar, the tabs, the explorer and the pages: they are the editor's, on controls the library's fix does not touch.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The fix | The package alone | Nothing in the editor overrides the library's values | Placements set in the editor's own XAML |
| Tests of what the library tests already | A few, in the editor's window | They show that the bug is fixed here, and a later style of the editor's could bring it back | None |
| Where a tooltip opens with the bar at the top | Where the library puts it, above the entry | The library's choice, and not the default layout | A placement of the editor's own for that side |
| Other packages | Left as they are | The request names one package | A new round of updates |
