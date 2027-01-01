# FEATURE-8E40 — Minimap for the preview & hex view

**Status:** IN PROGRESS
**Type:** FEATURE
**Run:** feature/2027-01-01-minimap-preview-hex

## Objective

The Markdown preview and the hex view scroll with the same minimap as the text: a strip wide enough to aim at, in the vertical scrollbar's place, that shows which part is on screen and scrolls to where it is pressed or dragged.

## Context & constraints

- `EditorMinimap` knows nothing about editors: it is told fractions and raises `ScrollRequested`. What ties it to a scroll viewer (the window, the press, the wheel) is in `EditorPaneView`.
- `HexView` is used twice, by a hex tab and by the right panel. Its data context is a `HexViewModel`, which has no preferences: its hosts have them.
- The hex rows are all as tall, so the extent of their list is exact. The preview's is not: `VirtualizingStackPanel` takes the average height of the blocks on screen for all the others, and the extent changes with each scroll.
- `EditorMinimapTests.AHexTab_HasNoMinimap` is about the pane's own map, which stays hidden over a hex tab.
- 1.27.0 is prepared on this branch's history and not tagged.

## Decisions

| Decision | Rationale |
|---|---|
| The one setting, **Settings → Minimap**, is for every map | "Like done for documents"; a second switch would be one more thing to find |
| The scrollbar is hidden while the map is there, and back when it is off | As beside the text |
| The hex map marks the current row; the preview's map has no mark | The mark is the caret's, and the preview has none |
| The preview's map counts in characters of the text, not in pixels | The estimated extent would make the window change size and slip from under the pointer |
| A press on a map gives the keyboard to what it scrolls, outside the text | The scrollbars there do |

## PHASE01 — Shared minimap scrolling

**Status:** DONE

### Steps

1. `Views/MinimapScroller.cs`: ties an `EditorMinimap` to a `ScrollViewer` — reports the part on screen, answers a press, scrolls with the wheel.
2. `EditorPaneView` uses it, and keeps what is its own: the caret's mark.

### Acceptance criteria

- The text's minimap behaves as before; every existing test passes unchanged.

## PHASE02 — Minimap beside the hex rows

**Status:** DONE

### Steps

1. `HexView`: the map beside the list, a `ShowMinimap` property that its two hosts bind to the preferences, and the list's vertical scrollbar hidden while it is on.
2. The mark on the current row, following the keys, the mouse, and bytes that are replaced or cleared.
3. A press gives the rows the keyboard.
4. Wording of the setting; README; release notes; tests.

### Acceptance criteria

- In a hex tab and in the panel, a press or a drag on the map scrolls to that place, its bottom to the last row, and the window follows every scroll.
- The wheel over the map scrolls as over the rows.
- Turning the setting off brings the scrollbar back in both, at once.
- A large file still has only a screenful of rows realized and few pages read after a press.

## PHASE03 — Minimap beside the preview

**Status:** TODO

### Steps

1. Where a place on screen is in the text, and the other way round, from the blocks on screen and their offsets.
2. `MarkdownPreviewView`: the map beside the blocks, hidden with a message; the scrollbar hidden while it is on.
3. A press scrolls its place to the middle of the view; the ends of the map are the ends of the document.
4. README; release notes; tests, with blocks of very different heights.

### Acceptance criteria

- A press or a drag brings the text at that place on screen; the top and the bottom of the map reach the first and the last block.
- Scrolling down never moves the window up.
- It follows an edit, a resize and a change of font size.
- Turning the setting off brings the scrollbar back at once.

## Out of scope

- A picture of the content in the map; marks for headings, search hits or selected bytes.
- Scrolling the text and the preview together.
- A new version number.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| A setting for each map | One for all | It exists, and says what to expect | One per view |
| Which hex view | Both the tab and the panel | The same control, and both scroll | The panel only |
| A mark in the preview | None | No caret there | The text's caret: it is in another view, and the two do not scroll together |
| The preview's measure | Characters of the text | Known for every block, whether built or not | Pixels: estimated, and re-estimated on each scroll; blocks: a heading would count as much as a long table |
| The version | Notes added to 1.27.0 | It is not tagged, and no release was asked for | 1.28.0 |
