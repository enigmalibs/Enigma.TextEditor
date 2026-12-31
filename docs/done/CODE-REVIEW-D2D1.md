# CODE-REVIEW-D2D1 — [Medium] Timed-out pattern stays drawn

**Item:** CODE-REVIEW-D2D1 — [Medium] Timed-out pattern stays drawn
**Branch:** `review/code-review-d2d1-timed-out-pattern`
**Run:** feature/2026-12-31-packages-review-release

## Summary

A pattern became the highlight before it was searched with. After *Match timed out*, each repaint ran it over the screen again and could block for the same second.

- `VimSearchMotion` and `VimExCommands` (`:s`) call `SuppressHighlight` on a timeout.
- `SearchHighlightRenderer` keeps the last pattern that timed out and skips it. Each search compiles its own pattern, so the next one is drawn as before.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Vim/VimExCommands.cs`
  - `src/Enigma.TextEditor.Core/Vim/VimSearchMotion.cs`
  - `src/Enigma.TextEditor.Core/Vim/VimSharedState.cs`
  - `src/Enigma.TextEditor.Desktop/Views/SearchHighlightRenderer.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Vim/VimSearchHighlightTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/SearchHighlightTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-D2D1.md`
- Created:
  - `docs/done/CODE-REVIEW-D2D1.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where a timeout while drawing is remembered | In the renderer, per editor | Hiding it in the shared state raises an event that asks every editor to draw, during a draw. The cost is one second per pane showing such a text, once |
| `:s` with the same fault | Fixed too | It sets the highlight the same way |

## Deviations & follow-ups

- None.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3741 tests, 3737 passed, 0 failed, 4 skipped. Failures: none.
- Added: a search and a `:s` that time out leave no highlight, and the next search highlights (`VimSearchHighlightTests`); a pattern that times out only while drawing runs once (`SearchHighlightTests`). Without the renderer's change that test fails: the second draw takes 1014 ms.
