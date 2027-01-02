# FEATURE-4029 — Release 1.29.0

**Run:** bugfix/2027-01-02-tooltip-placement

## Summary

Version 1.29.0, for the tooltips of BUG-ACAB. The notes say where each tooltip opens now, and that Enigma.Avalonia.Desktop 1.7.0 brings it.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Enigma.TextEditor.Core.csproj`, `src/Enigma.TextEditor.Desktop/Enigma.TextEditor.Desktop.csproj`
  - `RELEASENOTES.md`, `README.md`, `SECURITY.md`
  - `docs/roadmap.md`, `docs/plan/FEATURE-4029.md`
- Created:
  - `docs/done/FEATURE-4029.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The dependencies' transitions | One: Enigma.Avalonia.Desktop 1.6.0 → 1.7.0 | It is the only package the run moved |

## Deviations & follow-ups

- Not done here, as planned: the merges, the tag, the push and the installer. `docs/RELEASE.md` has the steps.
- The tooltips were tested headless only: hover the title bar buttons and the navigation bar in the published build before handing it out.
- Fix cycles used: 0 of 3.

## Documentation sweep

- `docs/RELEASE.md` names no version that became wrong.

## Build/test evidence

- Baseline: the run's, in `docs/done/BUG-ACAB.md` (3994 tests, 4 skipped, 0 warnings).
- **Release build:** full rebuild, 0 warnings, 0 errors. Both assemblies carry `1.29.0` and the commit they were built from.
- **Suite in Release:** 4002 tests, 3998 passed, 0 failed, 4 skipped.
