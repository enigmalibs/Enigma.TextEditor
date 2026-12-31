# CODE-REVIEW-3B96 — [Low] macOS path case handled two ways

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-3b96-macos-path-case`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **COR-09** (Low) of `docs/review/2026-12-31-solution.md`: two rules decide whether two paths are the same file on macOS.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Core/Files/FilePaths.cs:15`
  - `src/Enigma.TextEditor.Desktop/Services/DocumentRegistry.cs:40`
- **Consequence:** the explorer compares exactly on macOS and the open documents ignore case. Renaming `a.txt` to `A.txt` there is refused as a name already taken, since the rename does not see it as a change of case only.
- **Rule:** review-standards `reference/solid.md` (one definition of a rule).

## Steps

The fix: one rule, in Core, used by both: exact on Linux, ignoring case on Windows and macOS.

1. `FilePaths` holds the comparer and the comparison; `DocumentRegistry.PathComparison` goes, and its callers use it.
2. Tests of the rule per platform.

## Acceptance criteria

- One definition is left, and every path comparison uses it.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Case-sensitive volumes on macOS and Windows.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which rule | Ignoring case on Windows and macOS, exact on Linux | It is what the open documents do already, and the default of both systems' volumes | Asking each volume |
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
