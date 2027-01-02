# FEATURE-B009 — Enigma editors for text fields

**Run:** feature/2027-01-02-enigma-shell-window

## Summary

Two of the application's three text fields are editors of Enigma.Avalonia.Desktop:

- **The name of a file or a folder**, asked by the explorer. The editor has a red frame and the reason under it while the name is refused. It takes the reason from the binding: `FileNamePromptViewModel` is an `INotifyDataErrorInfo`. The dialog still opens with the name selected without its extension.
- **The filter of the language list.**

The third, the details of an unexpected error, stays a text box.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Desktop/ViewModels/FileNamePromptViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/Views/FileNamePromptView.axaml`, `LanguagePickerView.axaml`, `UnhandledErrorView.axaml` (a comment)
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/FileNamePromptViewModelTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/DialogKeyboardTests.cs`, `FileExplorerViewTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-B009.md`
- Created:
  - `docs/done/FEATURE-B009.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The error details, planned as a `MultiLineTextEditor` | They stay a `TextBox` | In 1.6.0 that editor does not scroll down within a `MaxHeight`: measured with 80 lines in 220 px, its viewport was 1538 px high, so the end of a long stack was out of reach |
| The reason under the name | Wrapped, by a style of the view | The editor shows one line, and one that quotes a long file name was cut |

## Deviations & follow-ups

- Step 3 of the plan, and the acceptance criterion on the details, are met by the text box as it was: selectable, copied, not changed.
- For Enigma.Avalonia.Desktop: let `MultiLineTextEditor` scroll within a limited height, and wrap `PART_ErrorMessage` in both editors' templates.
- Fix cycles used: 2 of 3: test names that did not compile, then the style's selector, which has to name `BaseEditor`, the editors' style key.

## Documentation sweep

- Nothing became wrong.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-8652-PHASE01.md` (3946 tests, 4 skipped, 0 warnings).
- **This dev:** 0 warnings, 0 errors; 3994 tests, 3990 passed, 0 failed, 4 skipped.
- Tests added: 1: the reason shown at once, a long one on two lines, and Enter refused meanwhile. The tests of the name dialog and of the language list now look for the editors.
- Both dialogs were looked at, from a headless capture.
