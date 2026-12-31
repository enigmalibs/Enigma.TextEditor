# CODE-REVIEW-08A9 — [Critical] Unread session overwritten

**Item:** CODE-REVIEW-08A9 — [Critical] Unread session overwritten
**Branch:** `review/code-review-08a9-unread-session`
**Run:** feature/2026-12-31-packages-review-release

## Summary

A session file or an unsaved text that cannot be read is no longer replaced or deleted by the next write.

- `SessionFile.Read` says whether something unread is at risk (`IsAtRisk`) and whether reading again may help (`CanRetry`). A file it may not look at is no longer taken for a missing one.
- `SessionFile.SetAside` moves it to the quarantine names: the session with all its texts, or only the texts that were not read, while the rest of the session comes back.
- `SessionStore.Load` reads four times, 250 ms apart, then sets aside. When that fails as well, `Save` answers `false` for the rest of the run, which the close already treats as *ask about unsaved changes*.
- The status line says it, last in the start (`ISessionStore.LoadProblem`).

## Files/modules touched

- Modified:
  - `README.md`
  - `src/Enigma.TextEditor.Core/Sessions/SessionFile.cs`
  - `src/Enigma.TextEditor.Core/Sessions/SessionLoadResult.cs`
  - `src/Enigma.TextEditor.Desktop/Services/EditorLifecycle.cs`
  - `src/Enigma.TextEditor.Desktop/Services/ISessionStore.cs`
  - `src/Enigma.TextEditor.Desktop/Services/SessionStore.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Sessions/SessionTextFilesTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Infrastructure/FakeSessionStore.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Services/SessionStoreTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/SessionStartupTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-08A9.md`
- Created:
  - `docs/done/CODE-REVIEW-08A9.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| What happens to texts already in `unsaved.invalid` | They stay; new ones are added beside them | The folder was emptied at each new failure, which deleted the only copy left by the one before. The names are GUIDs, so they do not collide |
| Where the retries live | `SessionStore`, not `SessionFile` | Core's read stays one attempt with a plain answer; the wait belongs to the caller, off the UI thread |
| Who shows the message | `EditorLifecycle`, after the rest of the start | `Load` runs on the thread pool, and the restore's own message would replace it |

## Deviations & follow-ups

- `session.invalid.json` itself is still replaced by a later failure, as before: only the texts can be the user's only copy.
- `unsaved.invalid` is never emptied by the editor. It grows only when something fails.
- Fix cycles used: 0 of 3.

## Documentation sweep

- README, *Files*: what is moved aside, one text alone, and what happens when nothing can be moved.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3640 tests, 3634 passed, 2 failed, 4 skipped. Failures: the baseline's two.
- Added, 8 tests: 5 in `SessionTextFilesTests` (a text that is gone, one that is not text, adding to the set-aside folder, a session without read permission, nothing can be moved) and 3 in `SessionStoreTests` (held for a moment, held for good, neither read nor moved). `SessionStartupTests` now checks the message.
