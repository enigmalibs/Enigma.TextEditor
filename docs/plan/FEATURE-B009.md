# FEATURE-B009 — Enigma editors for text fields

**Status:** TODO
**Type:** FEATURE
**Run:** feature/2027-01-02-enigma-shell-window

## Objective

The application's text fields are the editors of Enigma.Avalonia.Desktop, where that makes sense.

## Context & constraints

- Three text fields are the application's own: the name asked by the explorer (`FileNamePromptView`), the filter of the language list (`LanguagePickerView`) and the read-only details of an error (`UnhandledErrorView`).
- Two belong to AvaloniaEdit's find and replace panel, which builds them itself.
- The settings page has number fields, `NumericUpDown`, with limits and steps.
- A single-line editor selects all its text when it takes the focus. The name field selects the name without its extension.

## Steps

1. The name field: an editor that shows its error itself, in place of the text block under it.
2. The filter: an editor with its placeholder.
3. The error details: a multi-line editor, read-only.
4. Tests and wording.

## Acceptance criteria

- The name field opens with the stem selected, shows why a name is refused, and Enter accepts a valid one.
- The filter takes the keyboard as the dialog opens; the arrows and Enter drive the list from it as before.
- The details can be selected and copied, not changed.

## Out of scope

- The find and replace panel.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The number fields | They stay `NumericUpDown` | `IntEditor` has no minimum, no maximum and no step, and gives each digit as it is typed: "1" on the way to "18" would be applied | `IntEditor`, with the limits checked by the view-model |
| The find and replace panel | Left alone | Its fields are parts of AvaloniaEdit's template, which looks them up as text boxes | A template of our own |
