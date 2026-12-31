# CODE-REVIEW-35DA — [High] Vim commands split emoji

**Item:** CODE-REVIEW-35DA — [High] Vim commands split emoji
**Branch:** `review/code-review-35da-vim-surrogate-pairs`
**Run:** feature/2026-12-31-packages-review-release

## Summary

An emoji is two UTF-16 units, and the engine counted units. `x` on one left half of it behind; the text could then not be encoded, so neither the file nor the session could be saved.

- `VimCharacters` (new) is the one place that steps by whole characters. The caret (`OnTheLine`), `VimLine.LastCaretOffset`, the ranges, the finds, the word ends, `x X r s ~ a p`, the visual commands and `.` go through it.
- `r😀` and `f😀` arrive as two keys: the parser waits for the second half. `VimCommand` carries it as `ArgumentSecondHalf`.
- `:s`: a match that ends inside a character is taken to its end, one that starts inside is skipped, and one whose replacement would still leave half a character is left as it was.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Vim/KeySequenceParser.cs`
  - `src/Enigma.TextEditor.Core/Vim/VimCommand.cs`
  - `src/Enigma.TextEditor.Core/Vim/VimCommandLine.cs`
  - `src/Enigma.TextEditor.Core/Vim/VimEngine.cs`
  - `src/Enigma.TextEditor.Core/Vim/VimFind.cs`
  - `src/Enigma.TextEditor.Core/Vim/VimFindRequest.cs`
  - `src/Enigma.TextEditor.Core/Vim/VimInsertRecorder.cs`
  - `src/Enigma.TextEditor.Core/Vim/VimLine.cs`
  - `src/Enigma.TextEditor.Core/Vim/VimRanges.cs`
  - `src/Enigma.TextEditor.Core/Vim/VimSearch.cs`
  - `src/Enigma.TextEditor.Core/Vim/VimSharedState.cs`
  - `src/Enigma.TextEditor.Core/Vim/VimSubstitute.cs`
  - `src/Enigma.TextEditor.Core/Vim/VimVisualSelection.cs`
  - `src/Enigma.TextEditor.Core/Vim/VimWhichWrap.cs`
  - `src/Enigma.TextEditor.Core/Vim/VimWords.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Vim/FakeVimBuffer.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-35DA.md`
- Created:
  - `src/Enigma.TextEditor.Core/Vim/VimCharacters.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Vim/VimWholeCharacterTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/VimWholeCharacterViewTests.cs`
  - `docs/done/CODE-REVIEW-35DA.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How `r` and the finds hold an emoji | A second `char` beside the argument | Every other argument is one `char`; a `Rune` or a string would change each command and its tests for this one case |
| What `.` means in a pattern | Unchanged: the dialect is .NET's, one unit | Rewriting the pattern would cost speed and make error messages point at text nobody typed. The matches are corrected instead |
| The column `j` and `k` keep | Still in UTF-16 units | The caret is pulled onto the character there, so it never splits one; screen columns are not what the engine counts |

## Deviations & follow-ups

- The engine is a port of Enigma.MarkdownEditor's (`src/Enigma.TextEditor.Core/Vim/README.md`): the same bug is likely there.
- Fix cycles used: 1: seven expectations of the new tests were wrong, and the fake buffer rubbed out one unit where the real editor rubs out the character. of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3719 tests, 3715 passed, 0 failed, 4 skipped. Failures: none.
- Added: `VimWholeCharacterTests` (66 cases) and `VimWholeCharacterViewTests` (2, in the real editor).
- Checked once, not kept: 1.2 million random command sequences over texts with emoji; none left half a character or put the caret inside one.
