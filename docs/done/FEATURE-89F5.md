# FEATURE-89F5 — Release 1.27.0

**Item:** FEATURE-89F5 — Release 1.27.0
**Run:** feature/2027-01-01-right-panel-markdown-hex

## Summary

1.27.0 is cut on the routine path for an app, with FEATURE-7470 (1.26.0) as the template. It ships everything this run built: the right panel, the Markdown preview and the hex view of a document. No dev was quarantined.

- `<Version>1.27.0</Version>` in both projects.
- `RELEASENOTES.md`: a dated section, which names the new dependency and its licence.
- README: the callout names 1.27 first.
- `SECURITY.md`: `1.27.x` is supported, `1.26.x` and earlier are not.
- `docs/RELEASE.md`: Markdig is among the BSD components whose notice goes with a build.

## Files/modules touched

- Modified:
  - `RELEASENOTES.md`, `README.md`, `SECURITY.md`, `docs/RELEASE.md`
  - `src/Enigma.TextEditor.Core/Enigma.TextEditor.Core.csproj`
  - `src/Enigma.TextEditor.Desktop/Enigma.TextEditor.Desktop.csproj`
  - `docs/roadmap.md`, `docs/plan/FEATURE-89F5.md`
- Created:
  - `docs/done/FEATURE-89F5.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The keyboard lost after `G` in a hex tab | In the notes, under *Hex tabs* | A user of 1.26 can meet it without the new panel |

## Deviations & follow-ups

- **For the user, before distributing:** merge into `develop` and `main`, tag `1.27.0` and push (`docs/RELEASE.md` §2 to 4); build the MSI on Windows with `packaging\windows\buildmsi.ps1`, which runs `git clean -dxf`, from a tree with nothing uncommitted.
- **Markdig's notice** has to go with a build handed to others, as NLog's and Oniguruma's already do. The repository has no third-party notices file yet.
- **To check on Windows and macOS:** the panel was run and looked at on Linux only, headless.
- Fix cycles used: 0 of 3.

## Documentation sweep

- README: the 1.13 entry of the callout called the explorer's button the first of the status bar; it is the third now.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-99BC-PHASE01.md` (3783 tests, 4 skipped, 0 warnings).
- **Release:** full build, 0 warnings, 0 errors; 3919 tests, 3915 passed, 0 failed, 4 skipped. The same in Debug at the phase before.
- Both assemblies carry `1.27.0+f609f93`, the run-branch tip the build was cut from.
- Checked against the starting commit: no settings file changed, the session's format did not, none of the three new shortcuts was in use, and Markdig is the only package that moved.
- `git tag -l '1.27*'`: empty.
