# CODE-REVIEW-EC35 — [Low] Failed moves leave stray files

**Item:** CODE-REVIEW-EC35 — [Low] Failed moves leave stray files
**Branch:** `review/code-review-ec35-failed-move-leftovers`
**Run:** feature/2026-12-31-packages-review-release

## Summary

Moving an entry to the trash writes its `.trashinfo` first. An access-denied failure left it there, describing a file that is not in the trash. The pointer to the active instance left its temporary file in the same way.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Files/LinuxTrashService.cs`
  - `src/Enigma.TextEditor.Core/Instances/ActiveInstanceFile.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Files/TrashServiceTests.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Instances/ActiveInstanceFileTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-EC35.md`
- Created:
  - `docs/done/CODE-REVIEW-EC35.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| What an access-denied move answers | It still throws, where the plan said `false` | `ITrashService` documents that exception, and `false` would offer a permanent delete the user has no right to either |
| A copy left by a move between two disks | Removed too, only while the original is still there | Found while building: .NET copies, then deletes, and leaves the copy when the delete is denied |

## Deviations & follow-ups

- None.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3766 tests, 3762 passed, 0 failed, 4 skipped. Failures: none.
- Added: a file in a read-only folder is reported and leaves nothing in the trash; a pointer that cannot be written leaves no temporary file.
- Checked once: a denied move from `/dev/shm` to `/tmp` left the copy behind before this change. The test for it is not kept, as it needs two disks.
