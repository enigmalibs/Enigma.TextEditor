# FEATURE-06A7 — Release 1.28.0

**Status:** DONE
**Type:** FEATURE
**Run:** feature/2027-01-02-enigma-shell-window

## Objective

Cut **1.28.0**, the minor bump of 1.27.0 (`x.y+1.z`), on the routine path for an app, with FEATURE-89F5 (1.27.0) as the template. It ships what this run built.

## Context & constraints

- An app, not a package: no pack, no push. `<Version>` is in both project files, and the two move together.
- The merges, the `1.28.0` tag, any push and the MSI are printed for the user, not run.
- The notes state only what the code does; a phase quarantined in this run is not in them.

## Steps

1. Check where the tag `1.27.0` is, and which changes since then the notes have to cover.
2. `<Version>1.28.0</Version>` in both project files.
3. `RELEASENOTES.md`: a dated `## 1.28.0` section above 1.27.0's.
4. The README's callout; `SECURITY.md` supports `1.28.x`.
5. Build and test in Release; check the version the assemblies carry.

## Acceptance criteria

- Both assemblies carry 1.28.0, and the Release build has no warning.
- The suite passes in Release, with no failure the run's baseline does not have.
- The notes say what moved in the window, and that it has not been run on Windows and macOS.

## Out of scope

- The tag, the merges, the push and the installer.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The version | 1.28.0 | The request says `x.y+1.z`; 1.27.0 is the current one | 2.0.0 |
| Other packages | Left as they are | The request names one package | A new round of updates |
