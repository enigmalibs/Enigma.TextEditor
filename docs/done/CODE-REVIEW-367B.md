# CODE-REVIEW-367B — [Medium] Tab scroll position is lost

**Item:** CODE-REVIEW-367B — [Medium] Tab scroll position is lost
**Branch:** `review/code-review-367b-tab-scroll-position`
**Run:** feature/2026-12-31-packages-review-release

## Summary

This closes the known issue of 1.25.0: each switch of tabs, and each restart, showed the top of the file.

- `EditorPaneView.RestoreScroll` sets the offset on the scroll viewer.
- With word wrap, on by default, an offset is not enough: lines not laid out yet count as one row, so the same offset was another line (83 for 59 in the test). A tab now keeps `TopLine` and `TopLineOffset`, and that line is laid out before the view goes to it.
- A position reached by the caret (`G`, a search) was recorded one step late, so a tab left at the end of a log came back elsewhere and stopped following it.
- `SessionTab` has the two values as optional fields: 1.25 ignores them, and a session without them uses the offset.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Sessions/SessionFile.cs`
  - `src/Enigma.TextEditor.Core/Sessions/SessionTab.cs`
  - `src/Enigma.TextEditor.Desktop/Services/WorkspaceSession.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/EditorTabViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/Views/EditorPaneView.axaml.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Sessions/SessionFileTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/SessionRestoreTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-367B.md`
- Created:
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/TabScrollPositionTests.cs`
  - `docs/done/CODE-REVIEW-367B.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Offset alone, as planned, or the line as well | The line as well | The offset alone brought back another line with the default settings |
| How a passing layout is kept from being recorded | A flag from the swap until the view is back | Copying the two offsets before the swap would still lose the place of a tab passed quickly |

## Deviations & follow-ups

- None.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3749 tests, 3745 passed, 0 failed, 4 skipped. Failures: none.
- Added, `TabScrollPositionTests`, in the real window: a switch of tabs with and without word wrap, part-way down a wrapped line; a tab passed on the way to another; a restart, both ways; a tab left at the end that goes on following.
