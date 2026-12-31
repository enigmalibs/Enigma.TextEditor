# FEATURE-7470 — Release 1.26.0

**Item:** FEATURE-7470 — Release 1.26.0
**Branch:** `feature/feature-7470-release-1-26-0`
**Run:** feature/2026-12-31-packages-review-release

## Summary

1.26.0 is cut on the routine path for an app, with FEATURE-614D (1.25.0) as the template. It ships everything this run built: 28 review findings and the package updates.

- `<Version>1.26.0</Version>` in both projects.
- `RELEASENOTES.md`: a dated section in the order a user meets the changes. The known issue of 1.25.0 is closed, so there is no *Known issue*.
- README: the callout names 1.26 first, and *Files* says that a save also asks after a restart and for another file's name.
- `SECURITY.md`: `1.26.x` is supported, `1.25.x` and earlier are not.
- The *Decisions* tables of two completion records of this run, left malformed, are put right.

## Files/modules touched

- Modified:
  - `RELEASENOTES.md`
  - `README.md`
  - `SECURITY.md`
  - `docs/done/CODE-REVIEW-4791.md`
  - `docs/done/CODE-REVIEW-575D.md`
  - `src/Enigma.TextEditor.Core/Enigma.TextEditor.Core.csproj`
  - `src/Enigma.TextEditor.Desktop/Enigma.TextEditor.Desktop.csproj`
  - `docs/roadmap.md`
  - `docs/plan/FEATURE-7470.md`
- Created:
  - `docs/done/FEATURE-7470.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| What the notes leave out | The findings a user cannot see: the disposals, the hosted instance server, the cancellation tokens, the comments | They are in the completion records |

## Deviations & follow-ups

- **For the user, before distributing:** merge into `develop` and `main`, tag `1.26.0` and push (`docs/RELEASE.md` §2 to 4); build the MSI on Windows with `packaging\windows\buildmsi.ps1`, which runs `git clean -dxf`, from a tree with nothing uncommitted.
- **To check on Windows:** the four tests skipped here, one of which has a new expected sentence for a locked file.
- **To check on macOS:** renaming a file to another case of its own name, and `SIGTERM`. Both were only read or tried on Linux.
- The emoji fix also belongs in Enigma.MarkdownEditor, which has its own copy of the Vim engine.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3783 tests, 3779 passed, 0 failed, 4 skipped. Failures: none.
- In Release: build and suite as above. The build in Debug and its suite were green at every item before.
- Both assemblies carry `1.26.0+caf80cb`, the run-branch tip the build was cut from.
- `dotnet list package --outdated`: nothing for any of the four projects.
- `git tag -l '1.26*'`: empty.
