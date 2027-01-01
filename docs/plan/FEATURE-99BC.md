# FEATURE-99BC — Markdown preview in a right panel

**Status:** IN PROGRESS
**Type:** FEATURE
**Run:** feature/2027-01-01-right-panel-markdown-hex

## Objective

A Markdown document can be read as it will look, beside its text. The preview is in a new panel on the right of the panes, opened from the **View** menu, from the text's right-click menu or with a button on the status bar. The panel can be resized, hidden for a moment and closed. The preview is read-only, except for its checkboxes: ticking one writes the `x` in the Markdown.

The same panel takes the hex view in FEATURE-9C73. It shows one view at a time, never both.

## Context & constraints

- **Layout.** `MainWindow.axaml`'s `FilesPage` grid holds the explorer, a splitter and `SplitHost`. The explorer's column is sized in the code-behind (`SizeExplorer`), which is the pattern to follow.
- **Status bar.** The explorer's toggle is first (`ToggleButton.explorerToggle`, no focus, files page only).
- **Panes.** `WorkspaceViewModel` is the `IPaneHost`; panes get what they share through it (`Preferences`, `Vim`, `VimShared`). `EditorContextMenu` gives the text's menu its actions.
- **Text.** `DocumentViewModel.Document` is an AvaloniaEdit `TextDocument`: snapshots are immutable and can be read from any thread, and an `ITextSourceVersion` translates an offset from one version to another.
- **Language.** `LanguageInfo.Id` is `markdown` for `.md`; an untitled document is `plaintext`.
- Core has no Avalonia dependency. The app has never made a network request.
- Probed: Markdig 1.5.1 gives each task marker's exact span, and throws `ArgumentException` on absurdly deep nesting.

## Decisions

| Decision | Rationale |
|---|---|
| Markdig (BSD-2-Clause, no dependency) in Core, and our own Avalonia rendering | It is the CommonMark/GFM parser of .NET and keeps source positions, which the checkboxes need |
| The panel follows the active document | There is one panel and there may be several panes |
| Offered for Markdown and plain-text documents; any other tab shows a sentence saying so | An untitled document has no language yet; C# read as Markdown is noise |
| Hide keeps the view and its place; close forgets them. A status button shows and hides its view, and is on while the view is on screen | The request names both, so they have to differ |
| Parsed from a snapshot on the thread pool, at most every 200 ms, never while hidden | Typing must not wait for the preview |
| One item per top-level block in a virtualized list; blocks whose source did not change are kept | A long document opens at once, and typing does not move the view |
| HTML is shown as its source; remote images are not fetched | A document must not run anything or reach the network because it was opened |

## PHASE01 — Markdown blocks with positions

**Status:** DONE

### Steps

1. Pin `Markdig` in `Directory.Packages.props` (Core group) and reference it from Core.
2. `Core/Markdown/`: a parser giving the top-level blocks of a text — each with its syntax node, its start and its source — and what the link definitions say, since they change how other blocks render. Extensions: pipe tables, task lists, strikethrough, autolinks, GitHub heading ids, YAML front matter.
3. Too deep a nesting is a result with a reason, not an exception.
4. Compare two parses: how many blocks at the start and at the end are the same.
5. Toggle a task marker: given a text and an offset, the one-character change, or nothing when there is no marker there.
6. Unit tests for each.

### Acceptance criteria

- Every block's source is the text at its position; the blocks are in order.
- An edit in one block leaves every other block equal; a changed link definition leaves none equal.
- `[ ]` becomes `[x]`, `[x]` and `[X]` become `[ ]`; an offset that is no longer on a marker changes nothing.

## PHASE02 — Markdown preview view

**Status:** DONE

### Steps

1. A base view-model for the panel's views: follows a document, refreshes when it changes, throttled, only while shown, and drops a result that is no longer current.
2. `MarkdownPreviewViewModel`: parses off the UI thread and updates an observable list, keeping unchanged blocks; a message when there is nothing to show.
3. `MarkdownPreviewView` and its renderer: headings, paragraphs, emphasis, strikethrough, code, fenced code, quotes, nested lists, task lists (checkboxes shown, not usable yet), tables, rules, links as text, HTML as its source, front matter. Selectable text. The editor's font size; its font for code.
4. Tests: the view-model over real documents, and the rendering headless, in both themes.

### Acceptance criteria

- Each listed construct renders, in light and dark.
- Typing in a document updates the preview, and the blocks that did not change keep their controls and the scroll its place.
- Nothing is parsed while the view is not shown.

## PHASE03 — Right panel & its openers

**Status:** DONE

### Steps

1. `SidePanelViewModel`: which view is open, whether it is on screen, the commands (toggle the preview, hide, close), what the active document allows. The workspace gives it the active document and hands it to the panes.
2. The panel: header with the view's name, a hide button and a × on the right; a splitter; half the room at first, then the share it was left at; a minimum width for the panel and the panes.
3. Openers: **View → Markdown Preview** (Ctrl+Shift+V), the text's right-click menu, and a toggle first on the status bar. All three show the same state.
4. Esc in the panel goes back to the text; hiding or closing it while it has the keyboard does too. Opening it leaves the keyboard in the text. Ctrl+wheel zooms there as over the text.
5. Help, README, tests.

### Acceptance criteria

- Each opener shows the preview, and the status button and the menu's check follow whichever was used.
- The panel resizes by its edge, comes back at its width and place after being hidden, and starts afresh after being closed.
- The preview follows the active tab and pane; a tab it cannot show gets a sentence.
- The panel is closed at every start.

## PHASE04 — Checkboxes write the source

**Status:** TODO

### Steps

1. Checkboxes in the preview can be clicked, or reached with Tab and toggled with Space.
2. A toggle changes the one character in the document: the offset is carried from the parsed version to the current one and checked to be a marker still.
3. The change is one undo step, marks the document as unsaved, and works with Vim on in every mode.
4. A toggled checkbox that had the keyboard keeps it.
5. Tests, README.

### Acceptance criteria

- Ticking writes `[x]` and unticking writes `[ ]`, nested and quoted lists included, and nothing else in the text changes.
- Undo takes it back, and the preview follows.
- A click on a checkbox the text has moved since still changes the right line.

## PHASE05 — Links & local images

**Status:** TODO

### Steps

1. A click on a link: `http`, `https` and `mailto` go to the system; `#heading` scrolls to it; a path to an existing file, from the document's folder, opens it in a tab. Anything else says on the status line that it was not opened.
2. Images from the disk, relative to the document's folder, read off the UI thread, never wider than the panel. Any other image shows its description as a link.
3. Tests, README, `SECURITY.md`'s scope.

### Acceptance criteria

- Each kind of link does the above, and no other scheme reaches the system.
- No image causes a network request; one that cannot be read shows its description.

## Out of scope

- Scrolling the preview and the text together; syntax colours in fenced code; printing or exporting.
- Footnotes, maths, diagrams, emoji shortcodes.
- Keyboard access to links in the preview.
- Keeping the panel in the session.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The engine | Markdig, own renderer | Source positions; maintained | `Markdown.Avalonia.Tight`, used in Enigma.WorkTracker: no positions; a parser of our own |
| Where the status button goes | First on the bar, before the explorer's | The request says "new left most" | Beside the right-hand items |
| What a hidden panel's button shows | Off | It says what is on screen, as the explorer's does | A third state |
| Shortcut | Ctrl+Shift+V | VS Code's for the same command, and free here | None |
| At the next start | Closed | "Shown only when the user opens it" | Restored with the session, as the explorer is |
| Font size | The editor's | Zoom already applies to every view of a file | A fixed size |
