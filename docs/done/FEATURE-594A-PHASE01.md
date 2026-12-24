# FEATURE-594A-PHASE01 — File stamps and text splices

**Item:** FEATURE-594A — Follow files changed on disk
**Branch:** `feature/feature-594a-phase01-file-stamps`
**Run:** feature/2026-12-24-feature-594a

## Summary

The two pieces of Core that following a file on disk rests on. Nothing calls them in the application yet.

- **`FileStamp`** (length, last write time in UTC) and **`DocumentFile.Stamp(path)`**: read by path, never opening the
  file; a symbolic link gives its target's stamp; `null` for a missing file, a folder or a path out of reach.
- **`DocumentContent.Stamp`**: `DocumentFile.ReadAsync` fills it, taken before the read, so a write landing meanwhile
  costs one more read and never hides a change. `Decode` leaves it `null`.
- **`TextSplice.Between(before, after)`**: the one replacement that turns a text into another. The shared start is
  taken first, so a repeated line appended to a log is an insertion at its end.

## Files/modules touched

- Created:
  - `src/Enigma.TextEditor.Core/Documents/FileStamp.cs`
  - `src/Enigma.TextEditor.Core/Documents/TextSplice.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Documents/FileStampTests.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Documents/TextSpliceTests.cs`
  - `docs/done/FEATURE-594A-PHASE01.md`
- Modified:
  - `src/Enigma.TextEditor.Core/Documents/DocumentContent.cs`
  - `src/Enigma.TextEditor.Core/Documents/DocumentFile.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Documents/DocumentFileTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-594A.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The splice theory | One theory per pair asserts the exact splice, `IsEmpty` and that applying it gives the new text | One set of pairs, every property checked on each |

## Deviations & follow-ups

- No deviation from the plan.
- **Pre-existing, left alone:** the baseline fails two tests on this Linux machine, not one as the plan says:
  - `HexMouseSelectionTests.APressPastTheLastByteOfAShortRow_SelectsItsLastByte` (the one the plan names);
  - `VimPointerViewTests.ADragOverTheLineNumbers_SelectsThoseLines_InLinewiseVisualMode` (expected `V-LINE`, got
    `NORMAL`): failed in 3 of 3 separate runs on the untouched tree, so it is not a flake.

## Documentation sweep

- Checked, nothing made untrue: `README.md`, `RELEASENOTES.md`, `SECURITY.md`, `docs/RELEASE.md`. No user-facing change.

## Build/test evidence

- **Run baseline** (run branch `feature/2026-12-24-feature-594a` @ `f99de9a`, before the first dev branch, Debug):
  - `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors;
  - `dotnet test --solution Enigma.TextEditor.slnx`: 3544 tests, 3538 passed, 2 failed (above), 4 skipped
    (environment-bound).
- **How the suite is run in this run:** the two test executables, split by class into processes run side by side. The
  last process takes every class the others do not name, so none is left out. On the baseline it gave the same 3544
  tests, the same 2 failures and the same 4 skipped as `dotnet test`.
- **This dev:**
  - `dotnet build Enigma.TextEditor.slnx`: 0 warnings, 0 errors;
  - whole suite: 3570 tests, 3564 passed, 2 failed (the baseline's), 4 skipped.
- Tests added (26): `FileStampTests` (8), `TextSpliceTests` (16), `DocumentFileTests` (2).
- `Enigma.TextEditor.Core.csproj` is unchanged: no Avalonia package.
- Fix cycles used: 0 of 3.
