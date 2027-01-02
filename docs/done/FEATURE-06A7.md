# FEATURE-06A7 — Release 1.28.0

**Run:** feature/2027-01-02-enigma-shell-window

## Summary

Version 1.28.0, for what this run built: the shell window, its settings and the two Enigma editors.

- The tag `1.27.0` holds everything `develop` had when the run started, so the notes cover this run only.
- The notes say what an upgrade changes that no setting puts back: the editor draws its own title bar, and on Linux the window has a shadow that takes 40 px on every side.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Enigma.TextEditor.Core.csproj`, `src/Enigma.TextEditor.Desktop/Enigma.TextEditor.Desktop.csproj`
  - `RELEASENOTES.md`, `README.md`, `SECURITY.md`
  - `docs/roadmap.md`, `docs/plan/FEATURE-06A7.md`
- Created:
  - `docs/done/FEATURE-06A7.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The dependencies' transitions | One: Enigma.Avalonia.Desktop 1.4.0 → 1.6.0 | It is the only package the run moved |

## Deviations & follow-ups

- Not done here, as planned: the merges, the tag, the push and the installer. `docs/RELEASE.md` has the steps.
- The window was tested and looked at headless only. It has not been run on a real display in this run, nor on Windows or macOS.
- Fix cycles used: 0 of 3.

## Documentation sweep

- `docs/RELEASE.md` names no version that became wrong.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-8652-PHASE01.md` (3946 tests, 4 skipped, 0 warnings).
- **Release build:** 0 warnings, 0 errors. Both assemblies carry `1.28.0` and the commit they were built from.
- **Suite in Release:** 3994 tests, 3990 passed, 0 failed, 4 skipped.
