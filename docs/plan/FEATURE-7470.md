# FEATURE-7470 — Release 1.26.0

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-7470-release-1-26-0`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Cut **1.26.0**, the minor bump of 1.25.0 (`x.y+1.z`), on the routine path for an app, with FEATURE-614D (1.25.0) as the template. It ships everything this run built.

## Context & constraints

- An app, not a package: no pack, no push. `<Version>` is in both project files, and the two move together.
- The merges, the `1.26.0` tag, any push and the MSI are printed for the user, not run. `buildmsi.ps1` starts with `git clean -dxf`, which this run may not do.
- The notes state only what the code does; an item quarantined in this run is not in them.
- 1.25.0's notes are history and are not edited.

## Steps

1. Check that the tag `1.26.0` does not exist, and that every item of the run is `DONE` or quarantined.
2. `<Version>1.26.0</Version>` in both project files.
3. `RELEASENOTES.md`: a dated `## 1.26.0` section above 1.25.0's — a summary, the fixes in the order a user meets them, *Upgrading from 1.25*, *Dependencies*, *Compatibility*, *Version*.
4. The README's callout and any section this run made wrong; `SECURITY.md` supports `1.26.x`.
5. Build and test in Release; check the version the assemblies carry.

## Acceptance criteria

- Both assemblies carry 1.26.0, and the Release build has no warning.
- The suite passes in Release, with no failure the run's baseline does not have.
- The notes list every dependency that moved, old and new.
- The known issue of 1.25.0 is gone from the new section if COR-05 is built.

## Out of scope

- The tag, the merges, the push and the installer.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The version | 1.26.0 | The request says `x.y+1.z`; 1.25.0 is the current one | 1.25.1; 2.0.0 |
| When | Last, after every other item | The request says *when all done* | A release per group |
