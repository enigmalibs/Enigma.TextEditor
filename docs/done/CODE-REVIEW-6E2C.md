# CODE-REVIEW-6E2C — [Medium] Counted search rescans the text

**Item:** CODE-REVIEW-6E2C — [Medium] Counted search rescans the text
**Branch:** `review/code-review-6e2c-counted-search`
**Run:** feature/2026-12-31-packages-review-release

## Summary

`50n` copied the text and ran the pattern over all of it fifty times, on the UI thread.

- `VimSearch.Find` takes the count. It numbers the matches in one pass; a second one is needed only when the count goes round the end, or goes backwards by more than one.
- `VimSearchMotion.Search` asks once and keeps its messages.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Vim/VimSearch.cs`
  - `src/Enigma.TextEditor.Core/Vim/VimSearchMotion.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Vim/FakeVimBuffer.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-6E2C.md`
- Created:
  - `tests/Enigma.TextEditor.Core.UnitTests/Vim/VimSearchCountTests.cs`
  - `docs/done/CODE-REVIEW-6E2C.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Collect the matches, as planned, or number them | Number them, in at most two passes | A pattern such as `.` has as many matches as the text has characters: collecting them would take four bytes for each |

## Deviations & follow-ups

- None.
- Fix cycles used: 1: the new test's own reference read past the end of the text. of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3738 tests, 3734 passed, 0 failed, 4 skipped. Failures: none.
- Added, `VimSearchCountTests`: for five patterns, both directions, every caret of a text and counts 1 to 70, the result equals that many single searches; `50n`, `99999n` and `99999N` copy the text once.
