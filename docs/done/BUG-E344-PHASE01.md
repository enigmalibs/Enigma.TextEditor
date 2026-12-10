# BUG-E344-PHASE01 — Read files other programs hold

**Item:** BUG-E344 — Open files held by other programs
**Branch:** `bugfix/bug-e344-phase01-shared-read`
**Run:** bugfix/2026-12-10-open-locked-files

## Summary

A file another program had open for writing could not be opened. The error was *The process cannot access the file
'…' because it is being used by another process*. Examples: a log being written, or a CSV open in a spreadsheet.

`DocumentFile.ReadAsync` read through `File.ReadAllBytesAsync`, which opens with `FileShare.Read`. That share mode
refuses to open a file that any other handle holds with write access. The probe that runs first, and the hex viewer,
already shared `ReadWrite | Delete`, so the probe succeeded and the read then failed.

- `DocumentFile.OpenForReading` (private) is the one way a document is opened for reading: `FileAccess.Read`,
  `FileShare.ReadWrite | FileShare.Delete`, asynchronous. `ProbeAsync` and `ReadAsync` both use it.
- `ReadAsync`:
  - checks the size cap on the open stream's length;
  - reads to the end into a buffer of that size;
  - checks the cap again on what it read, for a file that grew meanwhile.
  The `FileInfo` look before the open is gone.
- This fixes all three text reads: opening a file, restoring the session at start-up, and *Reopen with encoding*.
- A program that shares the file with no one (`FileShare.None`) still keeps it out. Nothing without administrator
  rights can read it. PHASE02 makes that error clearer.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Documents/DocumentFile.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Services/DocumentServiceTests.cs`
  - `docs/roadmap.md`, `docs/plan/BUG-E344.md`
- Created:
  - `tests/Enigma.TextEditor.Core.UnitTests/Documents/DocumentFileSharingTests.cs`
  - `docs/done/BUG-E344-PHASE01.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How to read to the end | `CopyToAsync` into a `MemoryStream` sized to the length, then `ToArray` | It handles every case in one path: a file that grows or shrinks while being read, and a stream that cannot seek (length 0, read to its end). The extra copy is at most 32 MB |
| A stream that cannot seek | Length taken as 0, checked against the cap after the read | `Length` throws on such a stream. `File.ReadAllBytesAsync` read those too |
| Where the tests live | A new Core `DocumentFileSharingTests`, plus two `DocumentServiceTests` | The Core class owns the read. The Desktop tests prove that open, restore and reopen go through it |
| The other program in tests | A second `FileStream` held open during the read | Windows applies share modes between handles in one process as it does between processes |

## Deviations & follow-ups

- No deviation from the plan.
- Before the fix, a writer's handle (`FileAccess.Write`, `FileShare.ReadWrite`) made `File.ReadAllBytes` throw the
  draft's exact message. A shared read opened the same file (checked in PowerShell before the change).
- Follow-up, not done: saving over a file another program writes still fails when that program does not let others
  write or replace it. The save path is unchanged and refuses before writing anything (plan *Out of scope*).

## Documentation sweep

- Checked, and nothing made untrue: `README.md` (it says nothing about files in use), `RELEASENOTES.md` (FEATURE-8AB7
  writes 1.23.0's notes), `docs/RELEASE.md`. There is no `CLAUDE.md` or `AGENTS.md`.

## Build/test evidence

- **Run baseline** (run branch `bugfix/2026-12-10-open-locked-files` @ `448b3de`, before the first dev branch, SDK
  10.0.404):
  - `dotnet build Enigma.TextEditor.slnx -c Release --no-incremental`: 0 warnings, 0 errors;
  - `dotnet test --solution Enigma.TextEditor.slnx -c Release`: 3474 tests, 3472 passed, 0 failed, 2 skipped
    (`DocumentFileAtomicWriteTests.ASymbolicLink_StaysALink_AndTheFileItPointsAtIsWritten`,
    `DocumentFileAtomicWriteTests.AFilesPermissions_AreKept`, both Unix-only).
- **This dev:**
  - `dotnet build Enigma.TextEditor.slnx -c Release --no-incremental`: 0 warnings, 0 errors;
  - `dotnet test --solution Enigma.TextEditor.slnx -c Release`: 3487 tests, 3485 passed, 0 failed, 2 skipped (the
    baseline's).
- Tests added (13):
  - `DocumentFileSharingTests.AFileAnotherProgramHasOpen_IsRead` and `…_IsProbed`, four holders each:
    - `Write` / `ReadWrite` (a log writer);
    - `ReadWrite` / `Read` (a spreadsheet);
    - `ReadWrite` / `ReadWrite | Delete`;
    - `Read` / `Read`.
  - `DocumentFileSharingTests`:
    - `WhatAnotherProgramWroteBeforeTheRead_IsInTheText`;
    - `AFileAnotherProgramSharesWithNoOne_CannotBeRead` (Windows only);
    - `AFileBeyondTheLimit_IsStillRefused_WhileAnotherProgramHasItOpen`.
  - `DocumentServiceTests`:
    - `AFileAnotherProgramIsWriting_Opens`;
    - `AFileAnotherProgramIsWriting_ComesBackWithTheSession_AndReopensInAnotherEncoding`.
- Fix cycles used: 0 of 3.
