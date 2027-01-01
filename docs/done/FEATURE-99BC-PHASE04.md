# FEATURE-99BC-PHASE04 — Checkboxes write the source

**Item:** FEATURE-99BC — Markdown preview in a right panel
**Run:** feature/2027-01-01-right-panel-markdown-hex

## Summary

A checkbox ticked in the preview writes its `x` in the Markdown, and unticked takes it out.

- A click, or Space once Tab has reached it, changes the one character between the brackets. Nothing else in the text moves: caret, selection and mode stay.
- The marker's place is carried from the version of the text that was parsed to the current one, then checked to be a marker still. If it is gone, nothing is written and the box goes back.
- The change is one undo step. An insert session in Vim's mode holds an undo step open, so it is ended before the change and another started after it; `.` still repeats everything that was typed.
- Ctrl+Z and Ctrl+Y work from the panel, on the document it shows.
- A block that is edited keeps its place in the list and its control, so the checkbox that had the keyboard has it after the preview has followed.

## Files/modules touched

- Created:
  - `src/Enigma.TextEditor.Desktop/ViewModels/ParsedMarkdown.cs`, `Views/MarkdownTaskBox.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Vim/VimOutsideChangeTests.cs`
  - `docs/done/FEATURE-99BC-PHASE04.md`
- Modified:
  - `src/Enigma.TextEditor.Core/Vim/VimEngine.cs`, `VimInsertRecorder.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/DocumentViewModel.cs`, `MarkdownBlockViewModel.cs`, `MarkdownPreviewViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/Views/EditorPaneView.axaml.cs`, `MainWindow.axaml.cs`, `MarkdownBlockView.cs`, `MarkdownPreviewView.axaml`, `MarkdownPreviewView.axaml.cs`, `MarkdownRenderer.cs`, `SidePanelView.axaml.cs`, `VimEditorBehavior.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Infrastructure/MarkdownPreviewHost.cs`, `ViewModels/MarkdownPreviewViewModelTests.cs`, `Views/MarkdownPreviewViewTests.cs`, `Views/SidePanelViewTests.cs`
  - `README.md`, `docs/roadmap.md`, `docs/plan/FEATURE-99BC.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A tick during an insert session | The session goes on, its undo step cut in two | Leaving insert mode for a click in another panel would surprise; one shared step would undo the typing with the tick |
| Undo from the panel | Ctrl+Z and Ctrl+Y act on the document shown | The keyboard is in the panel after a click on a box, where the keys would do nothing |
| An edited block | Changed in place in the list | A new item would take the keyboard's place away and let the list move |
| Blocks off screen | Half a screen more is built on each side | Tab finds only checkboxes that exist |

## Deviations & follow-ups

- Tab reaches the checkboxes within half a screen of what is shown; farther ones are reached by scrolling.
- `DocumentViewModel.ReplaceAsOwnStep` is general on purpose: the hex panel's editing, later, needs the same.
- Fix cycles used: 0 of 3.

## Documentation sweep

- `README.md`: the *Markdown preview* paragraph says that checkboxes write the text.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-99BC-PHASE01.md` (3783 tests, 4 skipped, 0 warnings).
- **This dev:** 0 warnings, 0 errors; 3858 tests, 3854 passed, 0 failed, 4 skipped.
- Tests added: 13. They cover nested, quoted and numbered tasks, CRLF text, text moved or gone since, the keyboard, and undo without Vim and in its normal, insert and visual modes.
