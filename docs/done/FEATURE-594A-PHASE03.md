# FEATURE-594A-PHASE03 — Views keep their place or follow

**Item:** FEATURE-594A — Follow files changed on disk
**Branch:** `feature/feature-594a-phase03-view-follow`
**Run:** feature/2026-12-24-feature-594a

## Summary

Each pane decides for itself, as the file's new text goes in, whether it keeps its place or keeps to the end.

- **Something selected, or a visual mode:** caret, selection and scroll stay. A change that starts before the
  selection's end resets Vim to normal mode, since its anchor can no longer be trusted.
- **Nothing selected, caret on the last line:** the caret goes to the new end. The view scrolls with it only if the
  last line was on screen, so scrolling back to read is not undone.
- **Anything else:** nothing moves.
- **Insert mode** ends before the text goes in, because the undo history cannot be cleared inside its open group.
- **A tab left on the last line** (`EditorTabViewModel.KeepsToEnd`) comes back at the end if its text grew meanwhile.

## Files/modules touched

- Created:
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/DiskRefreshViewTests.cs`
  - `docs/done/FEATURE-594A-PHASE03.md`
- Modified:
  - `src/Enigma.TextEditor.Desktop/Views/EditorPaneView.axaml.cs`
  - `src/Enigma.TextEditor.Desktop/Views/VimEditorBehavior.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/EditorTabViewModel.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-594A.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| "The end is on screen" | Measured against `TextView.DocumentHeight`, within half a line | The scroll extent goes on past the text, until the last line is at the top (measured: 11761 against 11081); and bringing the caret into view stops about 3 px above the line's bottom |
| When to scroll to the end | Posted at `Background`, asked again when it runs | Synchronously, the scroll is cut to the old extent; a key pressed in between must win |
| A visual mode started on the empty last line | The caret is put back after the refresh | The editor's selection is empty there, so AvaloniaEdit moves the caret with the insertion and the selection would stretch at every append |
| Normal mode, a change after the caret | The engine is not told | `PlaceCaret` forgets the column `j` and `k` keep to: a growing log would lose it twice a second |
| What the refresh remembers | One private record, `RefreshPlace` | Four values that are only valid together, instead of the plan's three fields |

## Deviations & follow-ups

- **Deviations from the plan:**
  - `EndIsInView` does not use the extent (step 5): with it, following would never have started after `G`.
  - `AfterDiskRefresh()` takes no argument and is called only when the caret or the selection was touched or moved.
  - The tests compare the scroll with the text's height, not with `ExtentHeight - ViewportHeight`.
- **Follow-up, a bug that was there before:** a tab left scrolled with its caret elsewhere comes back at the top.
  `RestoreViewState` calls `Editor.ScrollToVerticalOffset`, which does not move the view in AvaloniaEdit 12. Checked on
  `d06fa8d` without any refresh: left at 5000, back at 0. Setting the scroll viewer's offset, as the minimap does,
  should fix it.
- Pre-existing failures: see `docs/done/FEATURE-594A-PHASE01.md`.

## Documentation sweep

- Checked, nothing made untrue: `README.md`, `RELEASENOTES.md`, `docs/RELEASE.md`, the key bindings help.

## Build/test evidence

- Baseline: see `docs/done/FEATURE-594A-PHASE01.md`.
- `dotnet build Enigma.TextEditor.slnx`: 0 warnings, 0 errors.
- Whole suite: 3601 tests, 3595 passed, 2 failed (the baseline's), 4 skipped.
- Tests added (18, `DiskRefreshViewTests`): without Vim, selections, carets, scrolled-away and past-the-end views, tabs
  and two panes; with Vim, visual modes, an insert session, `G` without a final line break and the kept column.
- Fix cycles used: 0 of 3. While the new tests were being written, the class was run alone three times, which led to
  the first two decisions above; the first run of the whole suite was green.
