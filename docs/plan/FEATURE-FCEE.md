# FEATURE-FCEE — Release 1.24.0

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-fcee-release-1-24-0`
**Run:** feature/2026-12-11-release-1-24-0

## Objective

Cut **1.24.0**, the minor bump of 1.23.0 (`x.y+1.z`, with `z` = 0). Use `dotnet-release`'s routine-release path for an
app, with FEATURE-8AB7 (1.23.0) as the template. The release ships the three items merged since the `1.23.0` tag:

- **FEATURE-C6A8:**
  - the explorer's right-click menu copies a file's or a folder's path, full or relative;
  - a right-click on a tab opens a menu: close it, the others, the ones to the right or all; copy its path; split it
    off right or down.
- **BUG-B555:** with vim on, a selection made with the mouse is a visual selection:
  - a drag and a Shift+click select charwise;
  - the line numbers select whole lines;
  - a menu Cut, Copy, Paste or Delete ends the visual mode;
  - a press inside a selection starts a new one instead of dragging the text.
- **BUG-5FB9:** syntax colours no longer go missing after a file is opened, after a tab switch or after a scroll.

The merges into `develop` and `main`, the `1.24.0` tag, any push and the MSI built for distribution are printed for the
user to run, not run here.

## Context & constraints

- **An app, not a package.** Neither project has a `PackageId`, so pack, push and `PackageReleaseNotes` do not apply.
  The version is `<Version>` in both csprojs, `1.23.0` today, and the two move together. `buildmsi.ps1` reads it from
  there.
- **Tags:** `1.23.0` is on `main` (`26094ab`). `1.24.0` does not exist. Tags are bare `X.Y.Z` and lightweight, on
  `main`'s merge commit.
- **The run starts on `feature/2026-12-11-paths-vim-mouse-colours` @ `00be5ac`.** That finished run, which holds the
  three items, is not merged into `develop` yet. Merging this run's branch brings it in too.
- **Since 1.23.0, only Desktop code changed.** There is no Core change, no package change and no new settings key.
  The session stays in format version 2 (`SessionState.CurrentVersion`).
- **Where the facts come from:** the notes take their user-visible facts from the six done docs:
  - `docs/done/FEATURE-C6A8-PHASE01.md`, `-PHASE02.md`;
  - `docs/done/BUG-B555-PHASE01.md`, `-PHASE02.md`;
  - `docs/done/BUG-5FB9-PHASE01.md`, `-PHASE02.md`;
  - the code and its `HelpCatalog` rows, for menu and key names.
- **1.23.0's notes are history and are not edited.**
- **BUG-4A17 is abandoned, superseded by BUG-5FB9.** 1.24.0 fixes the symptom that the *Known issue* line of
  1.20.0–1.23.0 describes, so that line is dropped and the fix is reported.
- **`SECURITY.md`** supports only the latest minor line, `1.23.x` today.
- **The dependency rule** (`Directory.Packages.props`):
  - the Avalonia set and its companions move together, and only together with Enigma.Avalonia.Desktop and
    Enigma.Icons.Avalonia;
  - Hosting tracks the .NET runtime band (10.0.x).
- **This run may not run `buildmsi.ps1`.** It starts with `git clean -dxf`, which `vibe-workflow` §5 forbids.

## Steps

1. Check that `git tag --list 1.24.0` is empty, and that FEATURE-C6A8, BUG-B555 and BUG-5FB9 are `DONE`.
2. Set `<Version>1.24.0</Version>` in both csprojs.
3. Run `dotnet list Enigma.TextEditor.slnx package --outdated`, then again with `--highest-patch`.
   - Apply only non-coupled bumps that stay in the .NET 10 band.
   - Hold back the Avalonia set unless Enigma.Avalonia.Desktop moved with it.
   - If the feed cannot be reached, record that and move nothing.
4. `RELEASENOTES.md`: add a dated `## 1.24.0 — <run date>` section above 1.23.0's, in the repository's style:
   - a summary;
   - *Copying paths from the explorer and the tabs* (C6A8): the two explorer items and their keys, the tab menu's seven
     items, what is disabled when, and the status line;
   - *Mouse selections are visual selections with vim on* (B555): drag, Shift+click, line numbers, menu edits, a press
     inside a selection, and what is unchanged (insert mode, Alt+drag, vim off);
   - *Syntax colours* (5FB9): what was wrong (a file opened plain, lines plain after a scroll) and that it is fixed;
   - *Upgrading from 1.23*: no new key, no format change, the MSI's name, the Linux upgrade;
   - *Dependencies*, *Compatibility*, *Version*. There is no *Known issue* section.
5. `README.md`:
   - the callout names 1.24 first, then 1.23, and so on. Reflow only the lines this release touches;
   - the *Tabs and panes* paragraph names the tab menu;
   - the *Vim* paragraph says that a mouse selection is a visual one;
   - the *Files* paragraph's explorer sentence names Copy Path and Copy Relative Path.
6. `SECURITY.md`: `1.24.x` is supported; `1.23.x` and earlier are not. Check whether the scope says anything 1.24.0
   makes untrue.
7. `docs/RELEASE.md`: fix anything 1.24.0 makes untrue, and leave the generic `X.Y.Z` steps as they are.
8. Pre-flight: a Release build with zero warnings whose assemblies carry `1.24.0`. Then run the Release suite, measured
   against the run's baseline.

## Acceptance criteria

- `dotnet build Enigma.TextEditor.slnx -c Release` is clean, with zero warnings, and the built assemblies carry
  `1.24.0`.
- `dotnet test --solution Enigma.TextEditor.slnx -c Release` has no failure that the run's baseline did not have.
- `RELEASENOTES.md` has one dated `1.24.0` section above 1.23.0's. It:
  - describes the user-visible changes of FEATURE-C6A8, BUG-B555 and BUG-5FB9, with menu and key names as the app
    spells them;
  - logs the dependency check;
  - has no *Known issue* about colours, and says that they are fixed.
- The README callout names 1.24, and its feature paragraphs name the tab menu, the explorer's path copies and
  visual mouse selections.
- `SECURITY.md` supports `1.24.x` only.
- `docs/RELEASE.md` says nothing that 1.24.0 makes untrue.

## Out of scope

- NuGet packaging, and a committed MSI profile.
- Printed for the user, not run here:
  - merging into `develop` and `main`;
  - tagging `1.24.0`;
  - pushing;
  - building the 1.24.0 MSI.
- Any change to the application's behaviour.
- Moving the Avalonia set on its own.
- The follow-ups the shipped items left open: block visual mode, Reveal in Explorer, Copy Relative Path on a tab, and
  the upstream TextMate reports.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Version number | 1.24.0 | The draft asks for `x.y+1.z` from 1.23.0, and `z` is 0. Nothing stored changes | 2.0.0 (nothing breaks); 1.23.1 (the draft asks for a minor bump) |
| Work-item shape | One single-phase FEATURE | `dotnet-release`: a routine release is one phase. The house releases since 1.1.0 are single-phase | Several phases (a docs-only split would review the same notes twice) |
| What ships | FEATURE-C6A8, BUG-B555, BUG-5FB9 | Exactly `git log 1.23.0..HEAD` | Waiting for more work |
| Starting point | The current `HEAD`, the finished `feature/2026-12-11-paths-vim-mouse-colours` run | `/vibe` cuts from `HEAD`, and the release must contain that run's work | Cutting from `develop`, which lacks it |
| The *Known issue* line | Dropped, and the notes say the colours are fixed | BUG-5FB9 supersedes BUG-4A17 and fixes its symptom | Keeping it |
| README feature paragraphs | Updated for the tab menu, the explorer's copies and visual mouse selections | The C6A8 done docs leave this to "the next release's notes and README pass"; the README describes the app as it is | Callout only |
| Notes shape | 1.23.0's, with one section per shipped item | The repository's own style | The template's *New Features · Fixes* headings |
| Release date | The run date | The date the release is cut | A future date |
| Coupled dependencies | Held back unless the whole set moves with Enigma.Avalonia.Desktop | `Directory.Packages.props`' rule | Bumping Avalonia alone |
| `SECURITY.md` scope | Unchanged, unless a line becomes untrue | Copying a path reads and writes no file; the clipboard gets a name the user already sees | A new scope line for path copies |
| Merges, tag, push | Printed in the end-of-run report, not run | `vibe-workflow` §5 forbids writing to `develop` or `main`, `tag` and `push` | Running them |
| `buildmsi.ps1` | Not run. Left to the user before distributing | It runs `git clean -dxf`, which §5 forbids | Running it |
| Pre-flight | A Release build and the Release suite, against a Release baseline taken on the run branch | `docs/RELEASE.md` §1 asks for both in Release | Debug only |
