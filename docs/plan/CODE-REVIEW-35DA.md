# CODE-REVIEW-35DA — [High] Vim commands split emoji

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-35da-vim-surrogate-pairs`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **COR-02** (High) of `docs/review/2026-12-31-solution.md`: vim commands work on half of a character outside the basic plane.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Core/Vim/VimEngine.cs:2353`
  - `src/Enigma.TextEditor.Core/Vim/VimEngine.cs:2375`
  - `src/Enigma.TextEditor.Core/Vim/VimEngine.cs:2391`
  - `src/Enigma.TextEditor.Core/Vim/VimRanges.cs:344`
- **Consequence:** an emoji is two UTF-16 units, and `x`, `X`, `r`, `s`, `v…d`, `h`, `l` and `$` count units. `x` on an emoji leaves half of it: the text can then not be encoded, so the save is refused and the session, with every unsaved change of every tab, is no longer kept. 11 of 13 commands tried fail.
- **Rule:** review-standards *Severities* (a bug with user-visible impact).

## Steps

The fix: step, delete and select by whole characters: the caret never rests between the two units of a pair, and an inclusive end takes both.

1. One internal helper in `Core/Vim` for the start, the end and the neighbours of the character at an offset.
2. Use it for the caret in normal and visual mode, `h`/`l`, inclusive ranges, `x`/`X`/`s`/`r`/`~`, `f`/`t` and the insert-mode step back on `Esc`.
3. Tests over each command with an emoji before, under and after the caret, with counts.

## Acceptance criteria

- No Vim command leaves half of a surrogate pair in the text or in a register.
- The caret never rests inside a pair in normal or visual mode.
- Text without such characters behaves as before: the existing suite is unchanged.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Grapheme clusters (combining accents, joined emoji), which Vim itself steps through by code point.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The unit a command works on | The code point: a surrogate pair is one character | It is Vim's own unit, and it is what the encodings need | Grapheme clusters |
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
