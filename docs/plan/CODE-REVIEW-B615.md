# CODE-REVIEW-B615 — [Medium] Font list offers unusable faces

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-b615-font-list-letters`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **COR-10** (Medium) of `docs/review/2026-12-31-solution.md`: the font list offers faces that have no Latin letters.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Desktop/Services/MonospaceFonts.cs:35`
- **Consequence:** a face is taken for monospace when its `i` and its `W` measure the same, and a letter the face does not have is measured in the face that stands in for it, which is often a monospace one. On this machine 475 of the 531 faces in the list have neither letter: the ones worth choosing are lost among them, and choosing one of them changes nothing but the few characters it does have.
- **Rule:** the documented contract of `MonospaceFonts.InstalledNames`.
- The same test picks the built-in face (`CODE-REVIEW-2C4E`), which must stay the one it is.

## Steps

The fix: ask the face itself for both letters and their widths, and leave out a face that lacks either.

1. `IsMonospace` reads both letters from the family's own typeface, not from drawn text.
2. Compare the list and the built-in face before and after on this machine.
3. Test that every listed face has the letters it is listed for.

## Acceptance criteria

- Every face in the list has an `i` and a `W` of its own, of the same width.
- The built-in face is unchanged.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Grouping the weights of one family (`JetBrainsMono NF Light`, …) under one name.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
| Whether to build it in this run | Yes, before the release | The finding is of the same review, in code this run already changed | Leaving it for a later release |
