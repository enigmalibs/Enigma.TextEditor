# FEATURE-4029 — Release 1.29.0

**Status:** DONE
**Type:** FEATURE
**Run:** bugfix/2027-01-02-tooltip-placement

## Objective

Cut **1.29.0**, the minor bump of 1.28.0 (`x.y+1.z`), on the routine path for an app, with FEATURE-06A7 (1.28.0) as the template. It ships BUG-ACAB.

## Context & constraints

- An app, not a package: no pack, no push. `<Version>` is in both project files, and the two move together.
- The merges, the `1.29.0` tag, any push and the MSI are printed for the user, not run.
- The notes state only what the code does.
- The tag `1.28.0` is on the commit this run starts from: the notes cover this run only.

## Steps

1. `<Version>1.29.0</Version>` in both project files.
2. `RELEASENOTES.md`: a dated `## 1.29.0` section above 1.28.0's.
3. The README's callout; `SECURITY.md` supports `1.29.x`.
4. Build and test in Release; check the version the assemblies carry.

## Acceptance criteria

- Both assemblies carry 1.29.0, and the Release build has no warning.
- The suite passes in Release, with no failure the run's baseline does not have.
- The notes say where the tooltips open now, and which package brings it.

## Out of scope

- The tag, the merges, the push and the installer.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The version | 1.29.0 | The request says `x.y+1.z`; 1.28.0 is the current one | 1.28.1, although the release only fixes |
