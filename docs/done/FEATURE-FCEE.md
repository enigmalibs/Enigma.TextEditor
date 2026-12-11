# FEATURE-FCEE — Release 1.24.0

**Item:** FEATURE-FCEE — Release 1.24.0
**Branch:** `feature/feature-fcee-release-1-24-0`
**Run:** feature/2026-12-11-release-1-24-0

## Summary

1.24.0 is cut on `dotnet-release`'s routine path for an app, with FEATURE-8AB7 (1.23.0) as the template. It ships the
three items merged since the `1.23.0` tag:
- FEATURE-C6A8: path copies in the explorer, and the tab menu;
- BUG-B555: with vim on, mouse selections are visual selections;
- BUG-5FB9: syntax colours after an open or a scroll.

- **Version:** `<Version>1.24.0</Version>` in both csprojs (was 1.23.0). `buildmsi` reads it from there and now builds
  `Enigma.TextEditor.1.24.0.msi`.
- **`RELEASENOTES.md`:** a dated `## 1.24.0 — 2026-12-11` section above 1.23.0's. It has:
  - a summary;
  - one section per shipped item: *Copying a path from the explorer*, *A menu on the tabs*, *Mouse selections are
    visual selections with Vim on* and *Syntax colours stay on*;
  - *Upgrading from 1.23*, *Dependencies*, *Compatibility* and *Version*.
  - It has no *Known issue* section. The colours section says that the known issue of 1.10–1.23 is fixed.
- **README:**
  - the callout names 1.24 first, then 1.23. Its first three lines became seven, and the old fourth line follows
    them unchanged;
  - *Tabs and panes* names the tab menu;
  - *Vim*'s visual-mode bullet says that the mouse enters it;
  - *Files* names the explorer's two copies and their keys.
- **`SECURITY.md`:** `1.24.x` is supported; `1.23.x` and earlier are not. Its scope still holds.
- **Dependencies:** none moved. Hosting is already on the latest 10.0 patch, and the Avalonia set is held back.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Enigma.TextEditor.Core.csproj`
  - `src/Enigma.TextEditor.Desktop/Enigma.TextEditor.Desktop.csproj`
  - `RELEASENOTES.md`, `README.md`, `SECURITY.md`
  - `docs/roadmap.md`, `docs/plan/FEATURE-FCEE.md`
- Created: `docs/done/FEATURE-FCEE.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Hosting 11.0.1 | Not taken | The .NET 11 band; the app targets .NET 10. 10.0.16 is already the latest 10.0 patch |
| Avalonia 12.1.6 and 12.2.1 | Held back at 12.1.4 | The set moves only with Enigma.Avalonia.Desktop, still 1.3.0 (`--outdated` lists no update for it) |
| Where the notes' facts come from | The six done docs, BUG-B555's audit table, and the code: `EditorPaneViewModel`'s can-execute rules, `FileExplorerViewModel.CopyTarget`, `WorkspaceViewModel.CopyPathAsync`'s status messages, `HelpCatalog`, `StatusBarViewModel`'s mode labels | The notes say only what ships and what is tested |
| Menu and section names | As the XAML and `HelpCatalog` spell them: **Copy Path**, **Copy Relative Path**, **Close to the Right**, *Files & tabs*, *Visual mode* | The names the user sees |
| How strongly the colours fix is worded | "Lines drawn before their colours were ready are coloured as soon as they are" | BUG-5FB9-PHASE02 leaves an upstream hazard open as a follow-up. That hazard is unconfirmed, so it is not a *Known issue*, and the notes promise only what the fix does |
| The brief plain display | Stated: "the first time its pane shows that language" | Each editor compiles its grammar once, off the UI thread, and shows the document plain meanwhile (`EditorAppearance`'s remarks) |
| README *Files* paragraph | One sentence added before "Dropped near an edge…". The line it shares with that sentence was already over 120 characters and is not reflowed | Only the lines this release touches change, as little as they can |

## Deviations & follow-ups

- No deviation from the plan.
- **Before distributing, for the user:**
  - build the 1.24.0 MSI with `packaging\windows\buildmsi.ps1` from a tree with nothing uncommitted. It runs
    `git clean -dxf`, which this run may not;
  - install it over the installed version, and check that *Installed apps* lists one *Enigma Text Editor* at 1.24.0
    (`docs/RELEASE.md` §6).
- **The user merges into `develop` and `main`, tags `1.24.0` and pushes** (`docs/RELEASE.md` §2–4). This run's branch
  holds the unmerged `feature/2026-12-11-paths-vim-mouse-colours` run, so merging it brings that run into `develop`
  too.
- Follow-up (from BUG-5FB9-PHASE02): the forced-tokenization hazard in AvaloniaEdit.TextMate's `TokenizeViewPort` may
  still leave lines uncoloured while scrolling a large file. If a user reports it, it becomes a *Known issue*.
- Follow-up: in the README's *Files* paragraph, "Dropped near an edge of a pane's text, they split…" reads as if "they"
  were the deleted files' tabs. This was true before this release too.
- Fix cycles used: 0 of 3.

## Documentation sweep

- This dev's own work: `RELEASENOTES.md`, the README callout and three feature paragraphs, and `SECURITY.md`, as above.
- Checked and left as they are:
  - `docs/RELEASE.md` (generic `X.Y.Z` steps);
  - `SECURITY.md`'s scope. A path copy reads and writes no file; *the syntax highlighting it runs over a file's text*
    still covers BUG-5FB9.
- There is no `CLAUDE.md` or `AGENTS.md`.

## Build/test evidence

- `git tag --list 1.24.0`: empty before the release. `1.23.0` is on `main` (`26094ab`).
- `dotnet list Enigma.TextEditor.slnx package --outdated` (2026-12-11):
  - Avalonia, Avalonia.Desktop, Avalonia.Fonts.Inter, Avalonia.Themes.Fluent, Avalonia.Headless and Avalonia.Skia
    have 12.2.1, and 12.1.6 with `--highest-patch`;
  - Microsoft.Extensions.Hosting has 11.0.1, and nothing with `--highest-patch`;
  - nothing else.
- **Run baseline:** on the run branch `feature/2026-12-11-release-1-24-0` @ `82a1ba0`, Release, before the dev branch
  was cut:
  - `dotnet build Enigma.TextEditor.slnx -c Release --no-incremental`: 0 warnings, 0 errors;
  - `dotnet test --solution Enigma.TextEditor.slnx -c Release`: 3544 tests, 3542 passed, 0 failed, 2 skipped. The two
    skips are environment-bound: `DocumentFileAtomicWriteTests.ASymbolicLink_StaysALink_AndTheFileItPointsAtIsWritten`
    and `DocumentFileAtomicWriteTests.AFilesPermissions_AreKept`.
- **This dev:**
  - `dotnet build Enigma.TextEditor.slnx -c Release --no-incremental`: 0 warnings, 0 errors;
  - `dotnet test --solution Enigma.TextEditor.slnx -c Release`: 3544 tests, 3542 passed, 0 failed, 2 skipped (the
    baseline's).
- `Enigma.TextEditor.Core.dll` and `Enigma.TextEditor.Desktop.dll` (Release) carry the informational version
  `1.24.0+82a1ba0…`, the run-branch tip the build was cut from.
- No tests were added, because the dev changes no code.
