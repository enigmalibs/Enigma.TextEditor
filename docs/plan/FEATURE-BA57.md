# FEATURE-BA57 — Release 1.22.0

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-ba57-release-1-22-0`
**Run:** bugfix/2026-12-07-ctrl-a-visual-line

## Objective

Cut **1.22.0**, the minor bump of 1.21.0 (`x.y+1.z`, with `z` = 0). Use `dotnet-release`'s routine-release path for an
app, with FEATURE-6C0E (1.21.0) as the template. The release ships BUG-E8C8: with Vim on, `Ctrl+A` and both Select
All menus select the whole document in linewise visual mode.

The merges into `develop` and `main`, the `1.22.0` tag, any push and the MSI built for distribution are printed for the
user to run, not run here.

## Context & constraints

- **An app, not a package.** Neither project has a `PackageId`, so pack, push and `PackageReleaseNotes` do not apply.
  The version is `<Version>` in both csprojs, `1.21.0` today, and the two move together. `buildmsi.ps1` reads it from
  there.
- **Tags:** `1.21.0` is on `main` (`51259a4`), and `main` has merged `develop` up to 1.21.0. `1.22.0` does not exist.
  Tags are bare `X.Y.Z` and lightweight, on `main`'s merge commit.
- **1.22.0 carries BUG-E8C8 only** (this run, both phases). Take the user-visible facts from its done docs.
- **1.21.0's notes are history and are not edited.**
- **No settings key, and no stored format change.** The behaviour change is `Ctrl+A` with Vim on.
- **BUG-4A17** is still quarantined, so the *Known issue* line stays.
- **`SECURITY.md`** supports only the latest minor line, `1.21.x` today.
- **The dependency rule** (`Directory.Packages.props`): the Avalonia set and its companions move together, and only
  together with Enigma.Avalonia.Desktop and Enigma.Icons.Avalonia. Hosting tracks the .NET runtime band (10.0.x).
- **This run may not run `buildmsi.ps1`.** It starts with `git clean -dxf`, which `vibe-workflow` §5 forbids.
- **It depends on BUG-E8C8.** If BUG-E8C8 is quarantined, this release has nothing to ship. Quarantine it with that
  reason instead of building it.

## Steps

1. Check that `git tag --list 1.22.0` is empty, and that BUG-E8C8 is `DONE`.
2. Set `<Version>1.22.0</Version>` in both csprojs.
3. `dotnet list Enigma.TextEditor.slnx package --outdated`, and `--highest-patch`. Apply only non-coupled bumps that
   stay in the .NET 10 band; hold back the Avalonia set unless Enigma.Avalonia.Desktop moved with it. If the feed
   cannot be reached, record that and move nothing.
4. `RELEASENOTES.md`: add a dated `## 1.22.0 — <run date>` section above 1.21.0's, in the repository's style:
   - a summary;
   - *Ctrl+A selects the whole file in visual line mode*: the key, the menus, `c` / `d` / `y` after it, insert mode
     and Vim off unchanged, Vim's increment given up;
   - *Upgrading from 1.21*: no new key, no format change, the MSI name, the Linux upgrade;
   - *Dependencies*, *Compatibility*, *Known issue* (BUG-4A17, by its symptom), *Version*.
5. `README.md`: the callout names 1.22 first, then 1.21, and so on. Reflow only the lines this release touches. In the
   Vim paragraph, mention `Ctrl+A` only if PHASE01's sweep did not already.
6. `SECURITY.md`: `1.22.x` is supported; `1.21.x` and earlier are not. Check whether the scope says anything 1.22.0
   makes untrue.
7. `docs/RELEASE.md`: fix anything 1.22.0 makes untrue, and leave the generic `X.Y.Z` steps as they are.
8. Pre-flight: a Release build with zero warnings whose assemblies carry `1.22.0`. Then the Release suite, measured
   against the run's baseline.

## Acceptance criteria

- `dotnet build Enigma.TextEditor.slnx -c Release` is clean, with zero warnings, and the built assemblies carry
  `1.22.0`.
- `dotnet test --solution Enigma.TextEditor.slnx -c Release` has no failure that the run's baseline did not have.
- `RELEASENOTES.md` has one dated `1.22.0` section above 1.21.0's. It:
  - describes BUG-E8C8's user-visible change, the key and the menus;
  - logs the dependency check;
  - keeps the BUG-4A17 known issue.
- The README callout names 1.22.
- `SECURITY.md` supports `1.22.x` only.
- `docs/RELEASE.md` says nothing that 1.22.0 makes untrue.

## Out of scope

- NuGet packaging, and a committed MSI profile.
- Printed for the user, not run here:
  - merging into `develop` and `main`;
  - tagging `1.22.0`;
  - pushing;
  - building the 1.22.0 MSI.
- Any change to the application's behaviour.
- Moving the Avalonia set on its own.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Version number | 1.22.0 | The draft asks for `x.y+1.z` from 1.21.0, and `z` is 0. Nothing stored changes | 2.0.0 (nothing breaks); 1.21.1 (the draft asks for a minor bump) |
| Work-item shape | One single-phase FEATURE, after BUG-E8C8 in the same run | `dotnet-release`: a routine release is one phase. The draft asks for it "when done" | A separate run; several phases |
| If BUG-E8C8 is quarantined | Quarantine this item too | A release whose only content is unmerged would ship nothing | Releasing anyway |
| Notes shape | 1.21.0's, with one section for the change | The repository's own style | The template's *New Features · Fixes* headings |
| Release date | The run date | The date the release is cut | A future date |
| Coupled dependencies | Held back unless the whole set moves with Enigma.Avalonia.Desktop | `Directory.Packages.props`' rule | Bumping Avalonia alone |
| Merges, tag, push | Printed in the end-of-run report, not run | `vibe-workflow` §5 forbids writing to `develop` or `main`, `tag` and `push` | Running them |
| `buildmsi.ps1` | Not run. Left to the user before distributing | It runs `git clean -dxf`, which §5 forbids | Running it |
| Pre-flight | A Release build and the Release suite, against a Release baseline taken on the run branch | `docs/RELEASE.md` §1 asks for both in Release | Debug only |
