# FEATURE-594A-PHASE05 — Ask before saving over a change

**Item:** FEATURE-594A — Follow files changed on disk
**Branch:** `feature/feature-594a-phase05-save-conflict`
**Run:** feature/2026-12-24-feature-594a

## Summary

Saving a buffer whose file another program changed since it was last read or written asks first: *Overwrite* or
cancel. Cancelling writes nothing, keeps the buffer and its unsaved changes, and shows no error.

Every save goes through the check: `Ctrl+S`, `:w`, `:wq`, *Save All*, the save of a close. Nothing is asked when the
file did not change, when it is gone (it is written anew), when the buffer never read it (text a session kept), or for
a *Save As* to another path, which the save picker asks about.

## Files/modules touched

- Created:
  - `docs/done/FEATURE-594A-PHASE05.md`
- Modified:
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs`
  - `src/Enigma.TextEditor.Desktop/Services/IDocumentService.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Infrastructure/EditorHarness.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Infrastructure/FakeConfirmationPrompt.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Services/DocumentServiceTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-594A.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Which text is saved | The one the buffer held when the save was asked for, taken before the check | The check looks at the disk away from the UI thread; a key typed meanwhile was written with the save. An existing test guards this |
| A clean buffer refreshed while the question is up | The text is taken again | The watcher goes on under the question: the older text would undo on the disk what the tab already shows |
| Two saves at once (`Ctrl+S` twice) | The stamp is also compared with the buffer's as it is by then, and nothing is asked while a save is writing | The second save would take the first one's write for another program's |

## Deviations & follow-ups

- **Deviation from the plan:** `MayOverwriteAsync` is not the first statement of `WriteAsync` (step 3): the text is
  taken before it. In the plan's order, `ASave_WritesTheTextItTookFirst_AndAKeystrokeMeanwhileLeavesTheBufferDirty`
  fails.
- **Known limit:** another program's write that lands between the check and the save's own write is still replaced
  without a question. The window is that of the save itself.
- Pre-existing failures: see `docs/done/FEATURE-594A-PHASE01.md`.

## Documentation sweep

- Checked, nothing made untrue: `README.md`, `RELEASENOTES.md`, `docs/RELEASE.md`, the key bindings help. The new
  question is for the next release item to describe, as planned.

## Build/test evidence

- Baseline: see `docs/done/FEATURE-594A-PHASE01.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- Whole suite: 3631 tests, 3625 passed, 2 failed (the baseline's), 4 skipped.
- Tests added (8, `DocumentServiceTests`): overwritten, declined, refreshed under the question, untouched file, two
  saves at once, deleted file, text a session kept, *Save As*.
- `DocumentServiceTests`, `DocumentServiceIoTests` and `DiskChangeWatcherTests` run 40 times, 8 at once: no failure.
- Fix cycles used: 2 of 3 — a new test that did not compile, then the order of the text and the check, above.
