# FEATURE-614D — Release 1.25.0

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-614d-release-1-25-0`
**Run:** feature/2026-12-24-release-1-25-0

## Objective

Cut **1.25.0**, the minor bump of 1.24.0 (`x.y+1.z`, with `z` = 0). Use `dotnet-release`'s routine-release path for an
app, with FEATURE-FCEE (1.24.0) as the template. The release ships the one item built since the `1.24.0` tag:

- **FEATURE-594A:** an open file that another program changes is shown as it now is:
  - the text is brought up to date in place, and the view keeps its place or follows the end of the file;
  - unsaved changes are never replaced, and a save over a file that changed asks first.

The merges into `develop` and `main`, the `1.25.0` tag, any push and the MSI built for distribution are printed for the
user to run, not run here.

## Context & constraints

- **An app, not a package.** Neither project has a `PackageId`, so pack, push and `PackageReleaseNotes` do not apply.
  The version is `<Version>` in both csprojs, `1.24.0` today, and the two move together. `buildmsi.ps1` reads it from
  there.
- **Tags:** `1.24.0` is on `main` (`097a1c3`). `1.25.0` does not exist. Tags are bare `X.Y.Z` and lightweight, on
  `main`'s merge commit.
- **The run starts on `feature/2026-12-24-feature-594a` @ `e0cd63f`.** That finished run is not merged into `develop`
  yet. Merging this run's branch brings it in too.
- **Since 1.24.0:** Core and Desktop code changed. There is no package change and no new settings key. The session stays
  in format version 2 (`SessionState.CurrentVersion`).
- **Where the facts come from:** `docs/done/FEATURE-594A-PHASE01.md` to `-PHASE05.md`, the tests they name, and the
  code, for messages and button names.
- **1.24.0's notes are history and are not edited.**
- **A bug older than this release** (follow-up of FEATURE-594A-PHASE03): a tab's scroll position is not restored when it
  is shown again. `Editor.ScrollToVerticalOffset` moves nothing in AvaloniaEdit 12.0.
- **`SECURITY.md`** supports only the latest minor line, `1.24.x` today.
- **The dependency rule** (`Directory.Packages.props`):
  - the Avalonia set and its companions move together, and only together with Enigma.Avalonia.Desktop and
    Enigma.Icons.Avalonia;
  - Hosting tracks the .NET runtime band (10.0.x).
- **This run may not run `buildmsi.ps1`.** It starts with `git clean -dxf`, which `vibe-workflow` §5 forbids.
- **The build machine is Linux.** Two view tests already fail on it (`docs/done/FEATURE-594A-PHASE01.md`). FEATURE-594A's
  manual check on Windows is still to be done.

## Steps

1. Check that `git tag --list 1.25.0` is empty, and that FEATURE-594A is `DONE`.
2. Set `<Version>1.25.0</Version>` in both csprojs.
3. Run `dotnet list Enigma.TextEditor.slnx package --outdated`, then again with `--highest-patch`.
   - Apply only non-coupled bumps that stay in the .NET 10 band.
   - Hold back the Avalonia set unless Enigma.Avalonia.Desktop moved with it.
4. Reproduce the scroll-position bug on this code, away from the repository, to word it exactly. If it does not
   reproduce, leave it out of the notes.
5. `RELEASENOTES.md`: add a dated `## 1.25.0 — <run date>` section above 1.24.0's, in the repository's style:
   - a summary;
   - the refresh: what is followed, how soon, and what it does to the undo history and to Vim's modes;
   - keeping the place or following the end;
   - unsaved changes, and the question before a save;
   - files that are deleted, locked or too large, and hex tabs;
   - *Upgrading from 1.24*, *Dependencies*, *Compatibility*, *Known issue* (step 4), *Version*.
6. `README.md`: the callout names 1.25 first, then 1.24, and so on. Add a paragraph on files changed on disk to
   *Files*. Reflow only the lines this release touches.
7. `SECURITY.md`: `1.25.x` is supported; `1.24.x` and earlier are not. The scope's line on reading a file says that an
   open file is read again by itself when it changes.
8. `docs/RELEASE.md`: fix anything 1.25.0 makes untrue, and leave the generic `X.Y.Z` steps as they are.
9. Pre-flight: a Release build with zero warnings whose assemblies carry `1.25.0`. Then run the Release suite, measured
   against the run's baseline.

## Acceptance criteria

- `dotnet build Enigma.TextEditor.slnx -c Release` is clean, with zero warnings, and the built assemblies carry
  `1.25.0`.
- The whole suite, in Release, has no failure that the run's baseline did not have.
- `RELEASENOTES.md` has one dated `1.25.0` section above 1.24.0's. It:
  - describes the user-visible changes of FEATURE-594A, with messages and buttons as the app spells them;
  - says that a refresh clears the undo history;
  - logs the dependency check.
- The README callout names 1.25, and *Files* says what happens when an open file changes on disk.
- `SECURITY.md` supports `1.25.x` only.
- `docs/RELEASE.md` says nothing that 1.25.0 makes untrue.

## Out of scope

- NuGet packaging, and a committed MSI profile.
- Printed for the user, not run here:
  - merging into `develop` and `main`;
  - tagging `1.25.0`;
  - pushing;
  - building the 1.25.0 MSI.
- Any change to the application's behaviour, the scroll-position bug included.
- Moving the Avalonia set on its own.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Version number | 1.25.0 | The draft asks for `x.y+1.z` from 1.24.0, and `z` is 0, as in every minor release before | 2.0.0 (nothing breaks); 1.24.1 (the draft asks for a minor bump) |
| Work-item shape | One single-phase FEATURE | `dotnet-release`: a routine release is one phase. The house releases since 1.1.0 are single-phase | Several phases (a docs-only split would review the same notes twice) |
| What ships | FEATURE-594A | Exactly `git log 1.24.0..HEAD` | Waiting for more work |
| Starting point | The current `HEAD`, the finished `feature/2026-12-24-feature-594a` run | `/vibe` cuts from `HEAD`, and the release must contain that run's work | Cutting from `develop`, which lacks it |
| The scroll-position bug | A *Known issue*, once reproduced | Users can see it, the repository's notes have had such a section (1.20–1.23), and a release changes no behaviour | Fixing it here (its own item); saying nothing |
| README | The callout, and one paragraph in *Files* | FEATURE-594A leaves the README to the release item; the README describes the app as it is | Callout only |
| `SECURITY.md` scope | The line on reading a file also covers reading it again by itself | The editor now reads a file without being asked, which is new to whoever looks for a defect there | Unchanged |
| Release date | The run date | The date the release is cut | A future date |
| Coupled dependencies | Held back unless the whole set moves with Enigma.Avalonia.Desktop | `Directory.Packages.props`' rule | Bumping Avalonia alone |
| MSI profile | None | `docs/RELEASE.md`: `buildmsi.ps1` writes the profile on every build | `dotnet-release`'s `msiProfiles/` |
| Merges, tag, push | Printed in the end-of-run report, not run | `vibe-workflow` §5 forbids writing to `develop` or `main`, `tag` and `push` | Running them |
| `buildmsi.ps1` | Not run. Left to the user before distributing | It runs `git clean -dxf`, which §5 forbids | Running it |
| Pre-flight | A Release build and the Release suite, against a Release baseline taken on the run branch | `docs/RELEASE.md` §1 asks for both in Release | Debug only |
