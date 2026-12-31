# CODE-REVIEW-5B83 — [Low] Undisposed semaphore and token

**Item:** CODE-REVIEW-5B83 — [Low] Undisposed semaphore and token
**Branch:** `review/code-review-5b83-dispose-singletons`
**Run:** feature/2026-12-31-packages-review-release

## Summary

Two singletons held a cancellation source and a semaphore and were not disposable, so a listing under way at the close was never cancelled. The container now disposes both with the host. What comes back later finds its work cancelled instead of an `ObjectDisposedException`, and a settings write still running at the end no longer hands its turn on.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Desktop/Services/SettingsWriter.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/FileExplorerViewModel.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/CompositionRootTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Infrastructure/EditorHarness.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/FileExplorerTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-5B83.md`
- Created:
  - `docs/done/CODE-REVIEW-5B83.md`

## Decisions taken at build time

None beyond the plan.

## Deviations & follow-ups

- None.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3764 tests, 3760 passed, 0 failed, 4 skipped. Failures: none.
- Added: disposing, twice, during a listing leaves no rows, and nothing is listed after it; the host disposes both classes.
