# CODE-REVIEW-1350 — [Low] IsOwner takes the session lock

**Item:** CODE-REVIEW-1350 — [Low] IsOwner takes the session lock
**Branch:** `review/code-review-1350-session-claim`
**Run:** feature/2026-12-31-packages-review-release

## Summary

Reading `SessionStore.IsOwner` created a folder and took the lock, so the owner was whoever asked first. The start now calls `TryClaim` before `Load`. `IsOwner` only reports, and no longer waits for a write in progress.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Desktop/Services/EditorLifecycle.cs`
  - `src/Enigma.TextEditor.Desktop/Services/ISessionStore.cs`
  - `src/Enigma.TextEditor.Desktop/Services/SessionStore.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Infrastructure/FakeSessionStore.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Services/SessionStoreTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/ExplorerSessionTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-1350.md`
- Created:
  - `docs/done/CODE-REVIEW-1350.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| What a second `TryClaim` does | Repeats the first answer | An instance that restored nothing must not take the session later and write over it |

## Deviations & follow-ups

- None.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3773 tests, 3769 passed, 0 failed, 4 skipped. Failures: none.
- Added: asking, loading and saving without a claim create nothing on the disk; of two stores one owns the session, and the other never takes it later.
