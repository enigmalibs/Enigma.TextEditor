# CODE-REVIEW-B828 — [High] :w {file} overwrites unasked

**Item:** CODE-REVIEW-B828 — [High] :w {file} overwrites unasked
**Branch:** `review/code-review-b828-write-over-file`
**Run:** feature/2026-12-31-packages-review-release

## Summary

`:w other.txt` wrote over an existing file without a word. It now asks *This file already exists*, and writes only on *Overwrite*.

- `DocumentService.MayOverwriteAsync` asks about another file whenever it is there; the path chosen in the save picker is marked as agreed to, because the picker asks by itself (`showOverwritePrompt`).
- A new name, and the buffer's own file, are written without this question.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs`
  - `src/Enigma.TextEditor.Desktop/Services/IDocumentService.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/HelpCatalog.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Services/DocumentServiceTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-B828.md`
- Created:
  - `docs/done/CODE-REVIEW-B828.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the question is asked | `DocumentService`, for every named path | `:w` is the only caller today; any later one gets the same protection |

## Deviations & follow-ups

- `:e new.txt` for a file that does not exist, then created by another program, is still replaced by `:w` without a question: its stamp is unknown. CODE-REVIEW-65AC covers buffers without a stamp.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3651 tests, 3647 passed, 0 failed, 4 skipped. Failures: none.
- Added, 2 theories (4 cases) in `DocumentServiceTests`: a named file that exists, answered yes and no; the buffer's own file and a new one. `SavingUnderAnotherName_LeavesTheQuestionToTheSavePicker` now goes through the picker, as its name says; it named the path itself and so pinned the bug.
