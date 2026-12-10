# FEATURE-8AB7 — Release 1.23.0

**Item:** FEATURE-8AB7 — Release 1.23.0
**Branch:** `feature/feature-8ab7-release-1-23-0`
**Run:** bugfix/2026-12-10-open-locked-files

## Summary

1.23.0 is cut on `dotnet-release`'s routine path for an app, with FEATURE-BA57 (1.22.0) as the template. It ships
BUG-E344:
- a file another program has open, even for writing, now opens;
- on Windows, a file another program locks outright is reported as locked, with what to do.

- **Version:** `<Version>1.23.0</Version>` in both csprojs (was 1.22.0). `buildmsi` reads it from there and now builds
  `Enigma.TextEditor.1.23.0.msi`.
- **`RELEASENOTES.md`:** a dated `## 1.23.0 — 2026-12-10` section above 1.22.0's. It has:
  - a summary;
  - *Files other programs have open now open*;
  - *Upgrading from 1.22*;
  - *Dependencies*, *Compatibility*, *Known issue* (BUG-4A17, by its symptom), *Version*.
- **README:** the callout names 1.23 first, then 1.22. Only its first four lines changed; the reflow reproduced the
  lines after them unchanged.
- **`SECURITY.md`:** `1.23.x` is supported; `1.22.x` and earlier are not. Its scope still holds.
- **Dependencies:**
  - Microsoft.Extensions.Hosting 10.0.15 → 10.0.16;
  - the Avalonia set held back at 12.1.4.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Enigma.TextEditor.Core.csproj`
  - `src/Enigma.TextEditor.Desktop/Enigma.TextEditor.Desktop.csproj`
  - `Directory.Packages.props`
  - `RELEASENOTES.md`, `README.md`, `SECURITY.md`
  - `docs/roadmap.md`, `docs/plan/FEATURE-8AB7.md`
- Created: `docs/done/FEATURE-8AB7.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Hosting 10.0.16 | Taken | A patch in the .NET 10 band, outside the coupled set. The suite runs green on it |
| Hosting 11.0.1 | Not taken | The .NET 11 band; the app targets .NET 10 |
| Avalonia 12.1.6 and 12.2.1 | Held back at 12.1.4 | The set moves only with Enigma.Avalonia.Desktop, still 1.3.0 (`--outdated` lists no update for it) |
| Where the notes' facts come from | BUG-E344's two done docs, its tests, and the callers of `DocumentService` (`FileIntake`, `ExCommandHandler`, `FileExplorerViewModel`, `WorkspaceSession`, `ToolsViewModel`) | The notes say only what ships and what is tested |
| Hex view in the notes | Not listed among what now opens | It already shared the file with writers before 1.23 |
| What the notes say about saving | "Can fail, as it did before", with the file left as it was | A writer that does not share deletion makes the move fail, and the in-place fallback then refuses too. Nothing is written either way. "Saves if the other program lets it" would overpromise |
| Menu names | **Tools → Reopen with Encoding**, **File → Save As** | As `MainWindow.axaml` spells them |

## Deviations & follow-ups

- No deviation from the plan.
- **Before distributing, for the user:**
  - build the 1.23.0 MSI with `packaging\windows\buildmsi.ps1` from a tree with nothing uncommitted. It runs
    `git clean -dxf`, which this run may not;
  - install it over the installed version, and check that *Installed apps* lists one *Enigma Text Editor* at 1.23.0
    (`docs/RELEASE.md` §6).
- **The user merges into `develop` and `main`, tags `1.23.0` and pushes** (`docs/RELEASE.md` §2–4).
- BUG-4A17 is still quarantined from an earlier run and is not in 1.23.0.
- Fix cycles used: 0 of 3.

## Documentation sweep

- This dev's own work: `RELEASENOTES.md`, the README callout and `SECURITY.md`, as above.
- Checked and left as they are: `docs/RELEASE.md` (generic `X.Y.Z` steps), and `SECURITY.md`'s scope (*the way
  Enigma.TextEditor reads a file* covers the change).

## Build/test evidence

- `git tag --list 1.23.0`: empty before the release. `1.22.0` is on `main` (`74d315d`).
- `dotnet list Enigma.TextEditor.slnx package --outdated` (2026-12-10):
  - Avalonia, Avalonia.Desktop, Avalonia.Fonts.Inter, Avalonia.Themes.Fluent, Avalonia.Headless and Avalonia.Skia
    have 12.2.1, and 12.1.6 with `--highest-patch`;
  - Microsoft.Extensions.Hosting has 11.0.1, and 10.0.16 with `--highest-patch`;
  - nothing else.
- Run baseline: in `docs/done/BUG-E344-PHASE01.md` (0 warnings; 3474 tests, 0 failed, 2 skipped).
- **This dev:**
  - `dotnet build Enigma.TextEditor.slnx -c Release --no-incremental`: 0 warnings, 0 errors;
  - `dotnet test --solution Enigma.TextEditor.slnx -c Release`: 3489 tests, 3487 passed, 0 failed, 2 skipped (the
    baseline's), on Hosting 10.0.16.
- `Enigma.TextEditor.Core.dll` and `Enigma.TextEditor.Desktop.dll` (Release) carry the informational version
  `1.23.0+e00c100…`, the run-branch tip the build was cut from.
- No tests were added, because the dev changes no code.
