# CODE-REVIEW-125D — [Low] Desktop file I/O not cancellable

**Item:** CODE-REVIEW-125D — [Low] Desktop file I/O not cancellable
**Branch:** `review/code-review-125d-document-cancellation`
**Run:** feature/2026-12-31-packages-review-release

## Summary

Core's file methods took a token that the Desktop services never gave. `OpenAsync`, `OpenHexAsync`, `RestoreAsync`, `ReopenWithEncodingAsync` and `ProbeAsync` now take one. An abandoned read throws `OperationCanceledException`, which is not a failure to show.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs`
  - `src/Enigma.TextEditor.Desktop/Services/IDocumentService.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Services/DocumentServiceTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-125D.md`
- Created:
  - `docs/done/CODE-REVIEW-125D.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Who gives a token today | Nobody: the callers are unchanged | A cancel button is out of the plan's scope; the default keeps every call as it was |

## Deviations & follow-ups

- None.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3770 tests, 3766 passed, 0 failed, 4 skipped. Failures: none.
- Added: each reading member, abandoned before it starts and while it reads, leaves the one open buffer and no message.
