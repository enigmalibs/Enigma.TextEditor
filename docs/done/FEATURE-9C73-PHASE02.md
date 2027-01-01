# FEATURE-9C73-PHASE02 — Bytes of the active document

**Item:** FEATURE-9C73 — Hex view in the right panel
**Run:** feature/2027-01-01-right-panel-markdown-hex

## Summary

`HexPanelViewModel` works out the bytes of the active document and follows it. It is on screen from PHASE03 on.

- With nothing unsaved, they are the file's own bytes, mixed line endings included. Otherwise they are exactly what a save would write, in the document's encoding and line endings. An untitled document has the second kind.
- A caption says which: `On disk, 1.5 KB` or `Not saved yet, 1.5 KB`.
- A change of the text, the encoding, the line endings, the file, or the file's stamp is followed, and so are a save and another program's change.
- A character that the encoding lacks is said with its line and column, in the place of the bytes. Once it is gone, the view is back where it was.

## Files/modules touched

- Created:
  - `src/Enigma.TextEditor.Desktop/ViewModels/DocumentBytes.cs`, `HexPanelViewModel.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/HexPanelViewModelTests.cs`
  - `docs/done/FEATURE-9C73-PHASE02.md`
- Modified:
  - `src/Enigma.TextEditor.Core/Documents/DocumentFile.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/DocumentPanelViewModel.cs`, `DocumentViewModel.cs`, `MarkdownPreviewViewModel.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Documents/DocumentFileTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-9C73.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A file that was named and never written | The bytes a save would write | There is nothing on the disk to read |
| The panel's work | Can now be asynchronous | Reading a file is |

## Deviations & follow-ups

- When the file is deleted while the panel shows it, its last bytes stay until something else changes.
- Fix cycles used: 0 of 3. One new test opened a file that did not exist the wrong way; the test was corrected.

## Documentation sweep

- Nothing became untrue.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-99BC-PHASE01.md` (3783 tests, 4 skipped, 0 warnings).
- **This dev:** 0 warnings, 0 errors; 3910 tests, 3906 passed, 0 failed, 4 skipped.
- Tests added: 8. They cover saved, changed and untitled documents, every encoding with every line ending, mixed line endings on the disk, a missing character, another program's change and a deleted file.
