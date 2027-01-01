# FEATURE-99BC-PHASE01 — Markdown blocks with positions

**Item:** FEATURE-99BC — Markdown preview in a right panel
**Run:** feature/2027-01-01-right-panel-markdown-hex

## Summary

Core can read a Markdown text as a list of top-level blocks, each with its place in the text. This is what the preview renders, and what its checkboxes need to find their marker again.

- `MarkdownText.Parse` runs Markdig with the GitHub set: tables, task lists, strikethrough, bare links, heading anchors, front matter. It touches nothing shared, so it can run on any thread.
- `UnchangedSince` counts the blocks at the start and the end that an edit left alone. A changed link definition leaves none.
- `MarkdownBlock.DistanceTo` gives an element's place inside its block, which holds when the block moves.
- `MarkdownTask` reads `[ ]`, `[x]` and `[X]`, and gives the character to write.
- A text nested too deeply, or longer than 1,048,576 characters, is a sentence to show rather than an exception.

## Files/modules touched

- Created:
  - `src/Enigma.TextEditor.Core/Markdown/MarkdownBlock.cs`, `MarkdownText.cs`, `MarkdownTask.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Markdown/MarkdownTextTests.cs`, `MarkdownTaskTests.cs`
  - `docs/done/FEATURE-99BC-PHASE01.md`
- Modified: `Directory.Packages.props`, `src/Enigma.TextEditor.Core/Enigma.TextEditor.Core.csproj`, `docs/roadmap.md`, `docs/plan/FEATURE-99BC.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A limit on the text | 1,048,576 characters | The editor opens up to 32 MB; laying that out as Markdown would block the window |
| Toggle or set a marker | Set: the caller says done or not done | A click on a stale preview then writes what the user saw themselves choose |
| Heading anchors when comparing blocks | Left out | They depend on the other headings; they will be looked up in the latest text instead |

## Deviations & follow-ups

- The plan's step 5 spoke of a toggle taking a text and an offset. The text lives in the editor's document, so Core reads and writes the marker, and PHASE04 applies it there.
- Fix cycles used: 0 of 3.

## Documentation sweep

- The comment of the Core group in `Directory.Packages.props`. The README's and the release notes' turn comes with the phases a user can see.

## Build/test evidence

- **Run baseline**, on the run branch @ `382cacf`, Debug, before the first dev's first change:
  - `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors;
  - `dotnet test --solution Enigma.TextEditor.slnx --no-build`: 3783 tests, 3779 passed, 0 failed, 4 skipped.
- From here on the suite runs as five parallel processes of the two test projects, which between them run every test: 3783 on the baseline too.
- **This dev:** 0 warnings, 0 errors; 3808 tests, 3804 passed, 0 failed, 4 skipped.
- Tests added: 25.
