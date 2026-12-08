# FEATURE-BA57 — Release 1.22.0

**Item:** FEATURE-BA57 — Release 1.22.0
**Branch:** `feature/feature-ba57-release-1-22-0`
**Run:** bugfix/2026-12-07-ctrl-a-visual-line

## Summary

1.22.0 is cut on `dotnet-release`'s routine path for an app, with FEATURE-6C0E (1.21.0) as the template. It ships
BUG-E8C8: with Vim on, `Ctrl+A` and both Select All menus select the whole file in linewise visual mode, so
`Ctrl+A` then `c` replaces everything.

- **Version:** `<Version>1.22.0</Version>` in both csprojs (was 1.21.0). `buildmsi` reads it from there and now builds
  `Enigma.TextEditor.1.22.0.msi`.
- **`RELEASENOTES.md`:** a dated `## 1.22.0 — 2026-12-07` section above 1.21.0's. It has:
  - a summary;
  - *Ctrl+A selects the whole file in visual line mode*;
  - *Upgrading from 1.21*;
  - *Dependencies*, *Compatibility*, *Known issue* (BUG-4A17, by its symptom), *Version*.
- **README:** the callout names 1.22 first, then 1.21. Only the callout's first five lines are reflowed.
- **`SECURITY.md`:** `1.22.x` is supported; `1.21.x` and earlier are not. Its scope still holds.
- **Dependencies:**
  - xunit.v3 4.0.3 → 4.0.4, test-only;
  - the Avalonia set held back at 12.1.4;
  - Microsoft.Extensions.Hosting kept at 10.0.15.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Enigma.TextEditor.Core.csproj`
  - `src/Enigma.TextEditor.Desktop/Enigma.TextEditor.Desktop.csproj`
  - `Directory.Packages.props`
  - `RELEASENOTES.md`, `README.md`, `SECURITY.md`
  - `docs/roadmap.md`, `docs/plan/FEATURE-BA57.md`
- Created: `docs/done/FEATURE-BA57.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| xunit.v3 4.0.4 | Taken | A patch, not in a coupled set, and test-only. The suite runs green on it |
| Avalonia 12.1.6 and 12.2.1 | Held back at 12.1.4 | The set moves only with Enigma.Avalonia.Desktop, which is still 1.3.0 (`--outdated` lists no update for it) |
| Hosting 11.0.0 | Not taken | The .NET 11 band; the app targets .NET 10, and no 10.0.x patch past 10.0.15 exists |
| Where the notes' facts come from | BUG-E8C8's two done docs and its tests (`VimSelectAllTests`, `VimSelectAllViewTests`) | The notes must say only what ships and what is tested |
| The visual commands the notes name | `>`, `<`, `~`, `u`, `U`, `J` | The Help's *Visual mode* section; `gu` / `gU` are the normal-mode spellings |
| README's Vim paragraph | Left as it is | It lists features, not keys. The callout and the Help name `Ctrl+A` |
| `docs/RELEASE.md` | Unchanged | Nothing in it names 1.21, and nothing 1.22.0 changes touches what it says |

## Deviations & follow-ups

- No deviation from the plan.
- **Before distributing, for the user:**
  - build the 1.22.0 MSI with `packaging\windows\buildmsi.ps1` from a tree with nothing uncommitted. It runs
    `git clean -dxf`, which this run may not;
  - install it over the installed version, and check that *Installed apps* lists one *Enigma Text Editor* at 1.22.0
    (`docs/RELEASE.md` §6).
- **The user merges into `develop` and `main`, tags `1.22.0` and pushes** (`docs/RELEASE.md` §2–4).
- Pre-existing, from the run's baseline (`docs/done/BUG-E8C8-PHASE01.md`): the
  `HexMouseSelectionTests.APressPastTheLastByteOfAShortRow_SelectsItsLastByte` failure and the Windows-only skip.
- BUG-4A17 is still quarantined from an earlier run and is not in 1.22.0.
- Fix cycles used: 0 of 3.

## Documentation sweep

- This dev's own work: `RELEASENOTES.md`, the README callout and `SECURITY.md`, as above.
- Checked and left as they are: `docs/RELEASE.md`, the README's Vim paragraph, and `SECURITY.md`'s scope (*the Vim
  engine's handling of what is typed into it* still covers the change).

## Build/test evidence

- `git tag --list 1.22.0`: empty before the release. `1.21.0` is on `main` (`51259a4`).
- `dotnet list Enigma.TextEditor.slnx package --outdated` (2026-12-07):
  - Avalonia, Avalonia.Desktop, Avalonia.Fonts.Inter, Avalonia.Themes.Fluent, Avalonia.Headless and Avalonia.Skia
    have 12.2.1, and 12.1.6 with `--highest-patch`;
  - Microsoft.Extensions.Hosting has 11.0.0, and nothing with `--highest-patch`;
  - xunit.v3 has 4.0.4;
  - nothing else.
- The run's baseline is recorded in `docs/done/BUG-E8C8-PHASE01.md`: 0 warnings; 3436 tests, 1 failed, 1 skipped.
- **This dev:**
  - `dotnet build Enigma.TextEditor.slnx -c Release --no-incremental`: 0 warnings, 0 errors;
  - `dotnet test --solution Enigma.TextEditor.slnx -c Release`: 3474 tests, 3472 passed, 1 failed, 1 skipped (the
    baseline's), on xunit.v3 4.0.4.
- `Enigma.TextEditor.Core.dll` and `Enigma.TextEditor.Desktop.dll` (Release) carry the informational version
  `1.22.0+bda389f…`, the run-branch tip the build was cut from.
- No tests were added, because the dev changes no code.
