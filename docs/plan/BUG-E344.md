# BUG-E344 — Open files held by other programs

**Status:** IN PROGRESS
**Type:** BUG
**Branch (PHASE01):** `bugfix/bug-e344-phase01-shared-read`
**Branch (PHASE02):** `bugfix/bug-e344-phase02-locked-message`
**Run:** bugfix/2026-12-10-open-locked-files

## Objective

Opening a file that another program has open fails with:

> This file could not be opened
> `<name>` — The process cannot access the file '`<path>`' because it is being used by another process.

A file must open whenever its bytes can be read at all, whatever other program has it open: a log another program
writes, a CSV open in a spreadsheet, a file a build tool holds. A read-only mode is acceptable if needed, but it is not
needed: reading never asks for write access.

## Context & constraints

- **The cause.** `DocumentFile.ReadAsync` reads through `File.ReadAllBytesAsync`, which opens the file with
  `FileShare.Read`. That share mode refuses to open the file next to any handle that has write access, so a file
  another program writes (or merely holds open for writing) cannot be read.
- **The rest of the read path is already right.** `DocumentFile.ProbeAsync`, which runs first when the file is opened,
  and the hex viewer's `FileByteSource` both open with `FileAccess.Read` and `FileShare.ReadWrite | FileShare.Delete`.
  So the probe succeeds and then the read fails.
- **Every text read goes through `DocumentFile.ReadAsync`:** `DocumentService.OpenAsync` (open, startup arguments,
  explorer, `:e`), `RestoreAsync` (the session at start-up) and `ReopenWithEncodingAsync`. A fix there covers all three.
- **A truly exclusive lock cannot be read.** A program that opens the file with no sharing (`FileShare.None`), or that
  locks a byte range of it, keeps every other program out on Windows. Only administrators can get past that (backup
  privilege, volume shadow copies). The editor can only say so clearly.
- **Saving is unchanged and already safe.** `DocumentFile.WriteBytesAsync` probes for write access first. A program
  that lets others read but not write makes the save fail, with nothing written. The user can still use Save As.
- **On Linux and macOS,** .NET emulates share modes with advisory `flock` locks, which only other .NET programs take.
  The fix is harmless there, and the problem mostly does not arise.
- Tests: Core `DocumentFileTests` / `TempDocumentFolder` over real files. Desktop `DocumentServiceTests` run with
  `EditorHarness` on the headless UI thread, and `harness.Messages.Errors` records the error dialogs. Platform-only
  tests use `Assert.SkipUnless(OperatingSystem.IsWindows(), …)`.

## Decisions

- **Read with the probe's share mode.** One private helper in `DocumentFile` opens a file for reading:
  `FileAccess.Read`, `FileShare.ReadWrite | FileShare.Delete`, asynchronous. Both `ProbeAsync` and `ReadAsync` use it.
- **The size cap moves onto the open handle.** The length is taken from the stream, not from a separate `FileInfo`.
  The cap and the read then see the same file.
- **What is read is a snapshot.** It is the bytes there when the read runs. A file that grows meanwhile is read up to
  the end the read reaches. A file that shrinks is not an error.
- **The buffer is not read-only.** Nothing about reading needs it, and the editor has no read-only text mode (the Vim
  layer stops routing keys when `IsReadOnly`).
- **An exclusive lock gets its own message (PHASE02),** on Windows. It says that another program has the file locked
  and lets no other program read it, and to close it there and open it again. Other failures keep the system's
  message.

## PHASE01 — Read files other programs hold

**Status:** DONE

### Steps

1. `DocumentFile`: add a private `OpenForReading(string path)`, which returns a `FileStream` with `Mode = Open`,
   `Access = Read`, `Share = ReadWrite | Delete` and `Options = Asynchronous`. `ProbeAsync` uses it in place of its
   inline options.
2. `DocumentFile.ReadAsync`: replace the `FileInfo` check and `File.ReadAllBytesAsync`:
   - open with `OpenForReading`;
   - throw `FileTooLargeException` when the stream's length is past `MaximumBytes` (a stream that cannot seek reports
     0 and is read to its end);
   - copy to the end into a buffer sized to that length, and refuse the result too if it went past the cap while being
     read;
   - decode as before.
3. The `ReadAsync` remarks say that the file is read while other programs have it open, even for writing, and that the
   bytes are those present when it is read.
4. Core tests (`DocumentFileTests`, or a new `DocumentFileSharingTests`), each with the file held by another handle
   while it is read:
   - held for writing with `FileShare.ReadWrite`, as a log writer holds it → `ReadAsync` returns the text;
   - held `ReadWrite` with `FileShare.Read`, as a spreadsheet holds it → `ReadAsync` returns the text;
   - held with `FileShare.ReadWrite | Delete` → `ReadAsync` and `ProbeAsync` both succeed;
   - held with `FileShare.None` (Windows only) → `IOException`. This documents the limit.
5. Desktop test (`DocumentServiceTests`): a file held for writing by another handle → `OpenAsync` returns the buffer
   with its text and no error. `RestoreAsync` of a session document on such a file → the buffer.

### Acceptance criteria

- With another handle holding the file for writing (`FileShare.ReadWrite`), or `ReadWrite` with `FileShare.Read`,
  `DocumentFile.ReadAsync` returns its text, and `DocumentService.OpenAsync` opens it with no error message.
- Session restore of such a file restores it.
- The existing size-cap test still passes: a file past `MaximumBytes` throws `FileTooLargeException` naming the file.
- Every existing `DocumentFile` and `DocumentService` test still passes.
- Zero warnings; the whole suite is green against the run's baseline.

## PHASE02 — Clear message for exclusive locks

**Status:** TODO

### Steps

1. `DocumentService`: a private `Describe(string fullPath, Exception failure)` builds the dialog's message:
   - on Windows, an `IOException` whose `HResult` is a sharing violation (`0x80070020`) or a lock violation
     (`0x80070021`) → `<name> — another program has it locked and lets no other program read it. Close it there, then
     open it again.`;
   - anything else → `<name> — <failure.Message>`, as today.
2. Use it in the three dialogs that report a read: `OpenAsync`, `OpenHexAsync` and `ReopenWithEncodingAsync`. The
   save dialog keeps its message.
3. Desktop tests (`DocumentServiceTests`, Windows only): a file held with `FileShare.None`:
   - `OpenAsync` → `null`, one error *This file could not be opened* whose message names the file and says *Close it
     there*;
   - `OpenHexAsync` → the same.
   A missing file still shows the system's message (the existing test, plus an assertion that it does not say
   *locked*).

### Acceptance criteria

- On Windows, opening a file held with `FileShare.None` shows *This file could not be opened* with the locked
  explanation, as text and as hex, and opens nothing.
- Every other read failure (missing file, no permission, too large) shows the message it showed before.
- Zero warnings; the whole suite is green against the run's baseline.

## Out of scope

- Reading a file under an exclusive lock: there is no way without administrator rights.
- A read-only mode for text buffers, and any warning in the window that another program has the file open.
- Watching the file for changes, or reloading it when another program writes it.
- Saving over a file another program holds. The save path is unchanged.
- The editor's own files (session, settings, instance file).
- Release notes: they are FEATURE-8AB7's.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Type | `BUG` | A file the hex viewer can read, and that every other editor opens, is refused by the text read only | `FEATURE` |
| Fix | Read with `FileShare.ReadWrite \| Delete`, as the probe and the hex viewer already do | The share mode is the whole cause. Reading never needs to keep writers out | Retrying the open; copying the file elsewhere first (needs the same access) |
| Read-only buffer | No: the file opens as any other | Reading needs no write access, so read-only is not needed to open it. The editor has no read-only text mode, and the Vim layer stops on `IsReadOnly`. The save already refuses safely | A new read-only mode, opened whenever another program holds the file (large, and it would stop Vim navigation) |
| Exclusive locks | A clear message, Windows only | Nothing without administrator rights can read such a file. An empty placeholder would mislead, and a save from it could destroy the file | An empty read-only placeholder; volume shadow copies (administrator only) |
| Retry on a lock | None | A transient exclusive lock is rare, and a retry would delay every real failure | A short backoff retry |
| Lock detection | `HResult` 0x80070020 / 0x80070021, Windows only | Those are the Win32 sharing and lock violations. On Unix, .NET reports a raw errno, and its locks are advisory and only between .NET programs | Matching the message text (localized); errno matching on Unix |
| Size cap | Checked on the open handle's length, and again after the read | One handle for the check and the read. A file that grows past the cap while being read is still refused | `FileInfo` before the open (a second look at the file) |
| A file written while it is read | Snapshot of what the read finds | The same as opening it a moment earlier or later | Locking the writer out (impossible without the share mode that caused the bug) |
| Phasing | The read, then the message | The read is the fix and stands alone; the message is a separate reviewable change in the Desktop project | One phase |
