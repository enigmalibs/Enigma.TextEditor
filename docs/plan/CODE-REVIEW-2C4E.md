# CODE-REVIEW-2C4E — [High] Default font not monospace

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-2c4e-monospace-default`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **XAML-01** (High) of `docs/review/2026-12-31-solution.md`: the default font is not monospace on a machine without one of the named faces.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Desktop/ViewModels/EditorPreferences.cs:20`
  - `src/Enigma.TextEditor.Desktop/ViewModels/EditorPreferences.cs:77`
  - `src/Enigma.TextEditor.Desktop/Views/MainWindow.axaml:100`
  - `src/Enigma.TextEditor.Desktop/Views/UnhandledErrorView.axaml:13`
- **Consequence:** on Linux the font system answers a family it does not have with a substitute, so the first name of the stack always matches: `Cascadia Mono` gives Noto Sans, a proportional face, and `monospace` is never reached. Columns, block selections and hex rows do not line up, and clicks in a short hex row pick the wrong byte. This is why two tests fail on Linux: with a monospace face they pass.
- **Rule:** review-standards `reference/xaml.md` §Resources (one definition); the purpose stated on `MonospaceStack`.

## Steps

The fix: build the family from the faces the machine really has: the first installed one of the named list, else the system's `monospace`. Use it at the three places that name a stack.

1. `MonospaceFonts`: resolve a list of names to those installed, ending with the generic family.
2. `EditorPreferences` uses it for the default and for a chosen face the machine does not have.
3. The ex line and the error details use the same family instead of their own lists.
4. Tests: the default family measures as monospace on this machine; a missing chosen face falls back to a monospace one.

## Acceptance criteria

- `MonospaceFonts.IsMonospace` holds for the default family on Linux.
- `HexMouseSelectionTests` and `VimPointerViewTests` pass in full on this Linux machine.
- One definition of the stack is left.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Bundling a monospace font with the application.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Fix the font or the two tests | The font | The tests are right: the default face is not monospace here | Skipping the tests on Linux; adding more names to the list |
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |
