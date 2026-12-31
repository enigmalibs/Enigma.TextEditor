# FEATURE-D6A2 — Update the other NuGet packages

**Item:** FEATURE-D6A2 — Update the other NuGet packages
**Branch:** `feature/feature-d6a2-other-packages`
**Run:** feature/2026-12-31-packages-review-release

## Summary

Every package is at its latest version: `dotnet list package --outdated` lists nothing.

| Package | From | To |
|---|---|---|
| Avalonia, .Desktop, .Themes.Fluent, .Fonts.Inter, .Headless, .Skia | 12.1.4 | 12.2.2 |
| Enigma.Icons.Avalonia | 1.0.0 | 1.1.1 |
| Microsoft.Extensions.Hosting | 10.0.16 | 11.0.1 |

No source file needed a change.

## Files/modules touched

- Modified:
  - `Directory.Packages.props`
  - `src/Enigma.TextEditor.Desktop/Enigma.TextEditor.Desktop.csproj`
  - `docs/roadmap.md`
  - `docs/plan/FEATURE-D6A2.md`
- Created:
  - `docs/done/FEATURE-D6A2.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The rule that Hosting follows the .NET band | Replaced by the reason it may leave it | 11.0.1 ships assets for `net10.0`, and the request asks for the latest version |

## Deviations & follow-ups

- **Found while starting the application:** it ignores a request to terminate (`SIGTERM`), so a logout or a system shutdown has to kill it. 1.25.0 with the old packages does the same. It is added to the review as ASYNC-05 and planned as an item of its own.
- Fix cycles used: 0 of 3.

## Documentation sweep

- The comments in `Directory.Packages.props` and the Desktop project file. The README names no package version.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3632 tests, 3626 passed, 2 failed, 4 skipped. Failures: the baseline's two.
- `dotnet list Enigma.TextEditor.slnx package` with `--outdated`, `--vulnerable --include-transitive` and `--deprecated --include-transitive`: nothing in any project.
- The application itself, started on this machine (Debug, .NET 10.0.3 runtime) with a settings folder of its own: the log shows the host started, the window up and the welcome dialog shown, with no warning.
