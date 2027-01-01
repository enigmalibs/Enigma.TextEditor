# FEATURE-9C73 — Hex view in the right panel

**Status:** IN PROGRESS
**Type:** FEATURE
**Run:** feature/2027-01-01-right-panel-markdown-hex

## Objective

The bytes of the document being edited can be seen beside its text, whether it was saved or not. The hex view opens in the right panel of FEATURE-99BC, in the preview's place, from the same three kinds of openers. It is read-only for now.

## Context & constraints

- **Depends on** FEATURE-99BC PHASE02 (the base view-model) and PHASE03 (the panel).
- `HexView` is bound to an `EditorTabViewModel` (its rows, `HexRow`, `HexSelection`, the copies) and has a Vim engine for its pane. It has to work without a tab and without a pane.
- `HexDocument` is over an `IByteSource`: `FileByteSource` holds the file open; `MemoryByteSource` is over bytes in memory.
- `DocumentFile.Encode` gives the bytes a save writes, and throws `UnrepresentableTextException` for a character the encoding lacks. `DocumentFile.Decode` is its inverse.
- A text document is at most 32 MB.

## Decisions

| Decision | Rationale |
|---|---|
| A saved document without unsaved changes shows its file's bytes; any other shows the bytes a save would write; the panel says which | A hex view has to be true to the disk, mixed line endings included; an untitled document has no file |
| The file is read into memory, not held open | On Windows an open handle would stop the save from replacing the file in one step |
| Hex tabs, **Open as Hex…** and **Reopen as Hex** stay | Binary files and those over 32 MB have no text to stand beside |
| On a hex tab, the panel says that the tab already shows the bytes | The same rows twice help nobody |

### Kept open for writing later (not planned, not built)

- The view reads a `HexViewModel`, never a tab or a file, so an edit has one place to arrive.
- The bytes come from the document's text and format, and `Decode` goes back: an edit can become a change of the text, with its undo and its unsaved mark.
- `IByteSource` stays read-only; nothing in the view assumes that the bytes cannot change, since they are already replaced under it on each refresh.

## PHASE01 — Hex view on its own view-model

**Status:** DONE

### Steps

1. `HexViewModel`: the document, the current row, the selection, the copies — moved out of `EditorTabViewModel`, which exposes one.
2. `HexView` binds to it and works without a pane: with Vim on, `j`, `k`, `gg` and `G` still move.
3. Replacing its document keeps the row, the selection and the scroll, cut to the new length.
4. The session, the status bar and the tests follow.

### Acceptance criteria

- Hex tabs behave as before; every existing hex test passes, changed only in how it reaches the members that moved.
- Replacing the document under the view moves nothing on screen while the row is still there.

## PHASE02 — Bytes of the active document

**Status:** DONE

### Steps

1. Core: read a file's bytes, sharing it with other programs and within the text limit (taken out of `ReadAsync`).
2. `HexPanelViewModel` on the panel's base view-model: the decision above, a caption (`On disk` or `Not saved yet`, with the size), and a message for a character that the encoding lacks or a file that cannot be read.
3. Refreshes on a change of text, encoding, line endings, file or stamp: `DocumentViewModel.DiskStamp` becomes observable.
4. Tests: saved, modified, untitled, each encoding and line ending, mixed line endings on the disk, a deleted file, a change made by another program.

### Acceptance criteria

- For a saved document the bytes equal the file's; for any other they equal what saving then writes.
- An edit, a change of encoding or line endings, a save and a change on the disk are each followed.

## PHASE03 — Hex in the panel & its openers

**Status:** TODO

### Steps

1. `SidePanelViewModel` takes the second view; opening one replaces the other.
2. Openers: **View → Hex View** (Ctrl+Shift+H), the text's right-click menu, and a toggle right after the preview's on the status bar.
3. Help, README, tests.

### Acceptance criteria

- Opening the hex view while the preview is shown replaces it, and both buttons follow; never both.
- It opens for a saved and for an untitled document, from each opener.
- Selecting and copying bytes work in the panel.

## Out of scope

- Writing bytes; following the caret from one view to the other; comparing.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which bytes | The file's when nothing is unsaved, else what a save would write | True to the disk, and defined for every document | Always the encoded text: hides mixed line endings; always the file: nothing for an untitled one |
| The existing hex tab | Kept as it is | It is the only view of a file that is not text | Replaced by the panel |
| Shortcut | Ctrl+Shift+H | H for hex, and free here | None |
