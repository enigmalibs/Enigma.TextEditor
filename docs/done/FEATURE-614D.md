# FEATURE-614D — Release 1.25.0

**Item:** FEATURE-614D — Release 1.25.0
**Branch:** `feature/feature-614d-release-1-25-0`
**Run:** feature/2026-12-24-release-1-25-0

## Summary

1.25.0 is cut on `dotnet-release`'s routine path for an app, with FEATURE-FCEE (1.24.0) as the template. It ships the
one item built since the `1.24.0` tag, FEATURE-594A: open files follow their changes on disk, and a save over such a
change asks first.

- **Version:** `<Version>1.25.0</Version>` in both csprojs (was 1.24.0). `buildmsi` reads it from there and now builds
  `Enigma.TextEditor.1.25.0.msi`.
- **`RELEASENOTES.md`:** a dated `## 1.25.0 — 2026-12-24` section above 1.24.0's: a summary, four sections on the
  feature, *Upgrading from 1.24*, *Dependencies*, *Compatibility*, *Known issue* and *Version*.
- **README:** the callout names 1.25 first, then 1.24. *Files* has a new paragraph on files that other programs change.
- **`SECURITY.md`:** `1.25.x` is supported; `1.24.x` and earlier are not. The scope has a new line: the editor reads an
  open file again by itself when it changes.
- **Dependencies:** none moved.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Enigma.TextEditor.Core.csproj`
  - `src/Enigma.TextEditor.Desktop/Enigma.TextEditor.Desktop.csproj`
  - `RELEASENOTES.md`, `README.md`, `SECURITY.md`
  - `docs/roadmap.md`, `docs/plan/FEATURE-614D.md`
- Created: `docs/done/FEATURE-614D.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Hosting 11.0.1 | Not taken | The .NET 11 band; the app targets .NET 10. 10.0.16 is already the latest 10.0 patch |
| Avalonia 12.1.6 and 12.2.2 | Held back at 12.1.4 | The set moves only with Enigma.Avalonia.Desktop, still 1.3.0 (`--outdated` lists no update for it) |
| The *Known issue* | Stated as "shows the top of its file" | Reproduced: FEATURE-594A-PHASE03's done doc ties it to a view scrolled away from the caret, but it happens with the caret on screen too (below) |
| `SECURITY.md` scope | A line of its own | Clearer than adding the watching to the line on reading a file, which lists the checks made at an open |
| Statements no test pins | Tried in a throw-away test, on a copy of the code outside the repository | The notes say only what the app does |

## Deviations & follow-ups

- **Deviation from the plan:** the security scope's new line stands by itself (step 7).
- **Follow-up, the bug behind the *Known issue*:** `EditorPaneView.RestoreViewState` calls
  `Editor.ScrollToVerticalOffset` and `ScrollToHorizontalOffset`, which move nothing in AvaloniaEdit 12.0. It deserves
  its own `BUG` item before long, since it also stops 1.25's following: a tab left at the end of a log and shown again
  before the log grows is at its top, and no longer scrolls until the caret moves or the view is scrolled down.
- **Before distributing, for the user:**
  - on Windows, open a log that another program keeps open while it writes, and press `G`: the tab must grow as the log
    does (`docs/plan/FEATURE-594A.md`, *Manual checks*). Nothing of FEATURE-594A has run on Windows yet. If the tab only
    changes when the writer closes the file, the notes' first section is not true there;
  - build the 1.25.0 MSI with `packaging\windows\buildmsi.ps1` from a tree with nothing uncommitted. It runs
    `git clean -dxf`, which this run may not;
  - install it over the installed version, and check that *Installed apps* lists one *Enigma Text Editor* at 1.25.0
    (`docs/RELEASE.md` §6).
- **The user merges into `develop` and `main`, tags `1.25.0` and pushes** (`docs/RELEASE.md` §2–4). This run's branch
  holds the unmerged `feature/2026-12-24-feature-594a` run, so merging it brings that run into `develop` too.
- **Pre-existing test failures on this Linux machine,** left alone:
  - `HexMouseSelectionTests.APressPastTheLastByteOfAShortRow_SelectsItsLastByte`;
  - `VimPointerViewTests.ADragOverTheLineNumbers_SelectsThoseLines_InLinewiseVisualMode`.
- Fix cycles used: 0 of 3.

## Documentation sweep

- This dev's own work: `RELEASENOTES.md`, the README callout and *Files*, and `SECURITY.md`, as above.
- Checked and left as it is: `docs/RELEASE.md` (generic `X.Y.Z` steps).
- There is no `CLAUDE.md` or `AGENTS.md`.

## Build/test evidence

- `git tag --list 1.25.0`: empty before the release. `1.24.0` is on `main` (`097a1c3`).
- `dotnet list Enigma.TextEditor.slnx package --outdated` (2026-12-24):
  - Avalonia, Avalonia.Desktop, Avalonia.Fonts.Inter, Avalonia.Themes.Fluent, Avalonia.Headless and Avalonia.Skia
    have 12.2.2, and 12.1.6 with `--highest-patch`;
  - Microsoft.Extensions.Hosting has 11.0.1, and nothing with `--highest-patch`;
  - nothing else.
- **Run baseline:** on the run branch `feature/2026-12-24-release-1-25-0` @ `8664207`, Release, before the dev branch
  was cut:
  - `dotnet build Enigma.TextEditor.slnx -c Release --no-incremental`: 0 warnings, 0 errors;
  - the whole suite, both test projects' Release builds run as parallel processes: 3631 tests, 3625 passed, 2 failed
    (the two above), 4 skipped.
- **This dev:** the same build, 0 warnings and 0 errors; the same suite, 3631 tests, 3625 passed, 2 failed (the
  baseline's), 4 skipped.
- `Enigma.TextEditor.Core.dll` and `Enigma.TextEditor.Desktop.dll` (Release) carry the informational version
  `1.25.0+8664207…`, the run-branch tip the build was cut from.
- Tried with the headless window, with Vim on and off (a throw-away test, not kept):
  - Ctrl+End, then a growing file: the view follows. Scrolled back: it stays. Scrolled down to the last line: it
    follows again;
  - a tab left with its caret on line 1 or 250 of 500, scrolled to 1000, 5000 or 9000, then shown again: at the top in
    10 of 10 cases, with its caret kept. The next motion brings the caret back on screen.
- No tests were added, because the dev changes no code.
