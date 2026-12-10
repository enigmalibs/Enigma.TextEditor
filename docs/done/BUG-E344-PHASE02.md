# BUG-E344-PHASE02 — Clear message for exclusive locks

**Item:** BUG-E344 — Open files held by other programs
**Branch:** `bugfix/bug-e344-phase02-locked-message`
**Run:** bugfix/2026-12-10-open-locked-files

## Summary

After PHASE01, a file is read whatever other programs do with it, unless one of them shares it with no one
(`FileShare.None`) or locks part of it. No program without administrator rights can read such a file. In that case
the system's *being used by another process* did not tell the user what to do.

- `DocumentService.Describe` (private) builds the read-failure message. On Windows, an `IOException` whose `HResult`
  is a sharing violation (`0x80070020`) or a lock violation (`0x80070021`) gives:
  `<name> — another program has it locked and lets no other program read it. Close it there, then try again.`
  Every other failure keeps `<name> — <system message>`, as before.
- Used by the three dialogs that report a read: *This file could not be opened* (text and hex) and *This file could
  not be reopened* (*Reopen with encoding*). The save dialog is unchanged.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Desktop/Services/DocumentService.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Services/DocumentServiceTests.cs`
  - `docs/roadmap.md`, `docs/plan/BUG-E344.md`
- Created: `docs/done/BUG-E344-PHASE02.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The message's last words | *Close it there, then try again.* | The same message serves open, hex open and *Reopen with encoding*. "Open it again" (the plan's wording) reads wrong for a reopen |
| Detection | Pattern match on `IOException { HResult: … }`, Windows only | .NET gives the Win32 code as the HRESULT on Windows. On Unix it gives a raw errno, which is not certain |
| Where the Windows-only tests skip | Before `fixture.RunAsync`, not inside the UI-thread lambda | A skip thrown on the dispatcher could be reported as a failure rather than a skip |

## Deviations & follow-ups

- The message ends *then try again* rather than the plan's *then open it again* (above).
- The existing missing-file test now also asserts that its message does not say *locked*, as the plan asked.
- On Linux and macOS, a file another .NET program holds with `FileShare.None` still shows the system's message. Locks
  there are advisory and taken only by .NET programs.

## Documentation sweep

- Checked, and nothing made untrue: `README.md`, `docs/RELEASE.md`. FEATURE-8AB7 writes 1.23.0's notes.

## Build/test evidence

- Run baseline: in `docs/done/BUG-E344-PHASE01.md` (0 warnings; 3474 tests, 0 failed, 2 skipped).
- **This dev:**
  - `dotnet build Enigma.TextEditor.slnx -c Release --no-incremental`: 0 warnings, 0 errors;
  - `dotnet test --solution Enigma.TextEditor.slnx -c Release`: 3489 tests, 3487 passed, 0 failed, 2 skipped (the
    baseline's).
- Tests added (2), both in `DocumentServiceTests` and Windows only:
  - `AFileAnotherProgramLocks_IsReportedAsLocked_AndOpensNothing`: text and hex open, the exact message;
  - `ReopeningAFileAnotherProgramHasSinceLocked_IsReportedAsLocked`.
- Test extended: `AFileThatCannotBeRead_IsReportedAndOpensNothing` (no *locked* for a missing file).
- Fix cycles used: 0 of 3.
