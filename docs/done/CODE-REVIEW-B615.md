# CODE-REVIEW-B615 — [Medium] Font list offers unusable faces

**Item:** CODE-REVIEW-B615 — [Medium] Font list offers unusable faces
**Branch:** `review/code-review-b615-font-list-letters`
**Run:** feature/2026-12-31-packages-review-release

## Summary

`MonospaceFonts.IsMonospace` measured drawn text. A letter a face lacks is drawn in the face standing in for it, so nearly every face without Latin letters passed for monospace. It now asks the face itself.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Desktop/Services/MonospaceFonts.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/EditorFontTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-B615.md`
- Created:
  - `docs/done/CODE-REVIEW-B615.md`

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
- The whole suite, both test projects run as parallel processes: 3776 tests, 3772 passed, 0 failed, 4 skipped. Failures: none.
- On this machine the list goes from 532 names to 57: the 475 that went have no Latin letters, and none was added. The built-in face is the same as before.
- Added: every listed face has an `i` and a `W` of its own.
