# FEATURE-99BC-PHASE02 — Markdown preview view

**Item:** FEATURE-99BC — Markdown preview in a right panel
**Run:** feature/2027-01-01-right-panel-markdown-hex

## Summary

The preview exists as a view and its view-model. Nothing opens it yet: PHASE03 gives it its panel.

- `DocumentPanelViewModel<TResult>` is the base of the panel's views. It follows a document, works on the thread pool over a snapshot 200 ms after a change, one piece of work at a time, and only while shown. A result for a document that was left is dropped. FEATURE-9C73 uses it for the bytes.
- `MarkdownPreviewViewModel` keeps the blocks that did not change as the same objects, and says why when it has nothing to show.
- `MarkdownRenderer` builds the controls: headings, running text, code, quotes, nested and task lists, tables, rules, front matter, HTML as its source. Style classes carry the colours, so a change of theme reaches what is on screen.
- `MarkdownBlockView` builds its block when measured, and again when the block or the font changes.

## Files/modules touched

- Created:
  - `src/Enigma.TextEditor.Core/Markdown/MarkdownListPlace.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/DocumentPanelViewModel.cs`, `MarkdownBlockViewModel.cs`, `MarkdownPreviewViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/Views/MarkdownBlockView.cs`, `MarkdownPreviewView.axaml`, `MarkdownPreviewView.axaml.cs`, `MarkdownRenderer.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Infrastructure/MarkdownPreviewHost.cs`, `ViewModels/MarkdownPreviewViewModelTests.cs`, `Views/MarkdownPreviewViewTests.cs`
  - `docs/done/FEATURE-99BC-PHASE02.md`
- Modified: `src/Enigma.TextEditor.Core/Markdown/MarkdownBlock.cs`, `MarkdownText.cs`, `tests/Enigma.TextEditor.Core.UnitTests/Markdown/MarkdownTextTests.cs`, `docs/roadmap.md`, `docs/plan/FEATURE-99BC.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A list as one block or one per item | One per item | A list of things to do can be the whole document: each keystroke or tick would build it all again |
| A very long block | Past 50,000 characters, its beginning as source; 300 rows of a table; 1,000 changes of look in a paragraph. Each but the last says so | Measured: one 1 MB paragraph took over 50 s to lay out, and the window waits for it |
| Neighbouring runs that look the same | Joined | The parser gives one per line; joined, the same 100,000 characters went from 2.6 s to a tenth of a second |
| HTML comments | Not shown | They are written not to be seen |
| `<br>` | A line break | It is how a table cell gets a second line |

## Deviations & follow-ups

- Text is selected within one block at a time, as each is its own text control. Follow-up if it is missed: a copy of the whole preview.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing made untrue: the view cannot be reached yet.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-99BC-PHASE01.md` (3783 tests, 4 skipped, 0 warnings).
- **This dev:** 0 warnings, 0 errors; 3828 tests, 3824 passed, 0 failed, 4 skipped.
- Looked at: a page with every construct, rendered headless in the dark and the light theme.
- Tests added: 20.
