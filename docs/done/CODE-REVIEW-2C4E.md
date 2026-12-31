# CODE-REVIEW-2C4E — [High] Default font not monospace

**Item:** CODE-REVIEW-2C4E — [High] Default font not monospace
**Branch:** `review/code-review-2c4e-monospace-default`
**Run:** feature/2026-12-31-packages-review-release

## Summary

On Linux the font system answers a family it does not have with a substitute, so the named list always stopped at its first name, `Cascadia Mono`, drawn in Noto Sans.

- `MonospaceFonts.BuiltIn` keeps only the names that measure as monospace, then `monospace`; if that is not monospace either, the first installed face that is.
- `MonospaceFonts.WithFallback` uses the chosen face when the machine has it, or when its substitute is monospace; otherwise the built-in family. The setting itself is kept.
- `EditorPreferences.MonospaceStack` and `MonospaceFamily` are gone. The ex line, the help and the error details use `MonospaceFonts.BuiltIn`.

## Files/modules touched

- Modified:
  - `src/Enigma.TextEditor.Core/Settings/AppSettings.cs`
  - `src/Enigma.TextEditor.Desktop/Services/MonospaceFonts.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/EditorPreferences.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/PreferencesViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/SettingsMenuViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/Views/HelpView.axaml`
  - `src/Enigma.TextEditor.Desktop/Views/MainWindow.axaml`
  - `src/Enigma.TextEditor.Desktop/Views/UnhandledErrorView.axaml`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/PreferencesTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/EditorFontTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/CODE-REVIEW-2C4E.md`
- Created:
  - `docs/done/CODE-REVIEW-2C4E.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How to tell whether a face is installed | By the name the resolved face gives itself | Avalonia adds a family to `SystemFonts` once it has been asked for, whichever face answered: the list says yes from the second call on |
| What a missing chosen face gives | The built-in family alone, the setting unchanged | A settings file carried to another machine must draw in a monospace face, and get its own font back on the first one |
| A chosen face that is installed but proportional | Used as chosen | The user asked for it by name; the font list only offers monospace ones |

## Deviations & follow-ups

- The baseline's two Linux failures are fixed: later devs of this run are held to no failure at all.
- Fix cycles used: 2. (1) `IsInstalled` looked in `SystemFonts`, which had learnt the missing name; now asks the resolved face. (2) `EveryPreference_AppliesAtOnce_AndIsWritten` chose a family no machine has; now an installed one. of 3.

## Documentation sweep

- Nothing in the README or the other documents was made wrong.

## Build/test evidence

- **Baseline:** the run's, in `docs/done/FEATURE-EEB0.md`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3643 tests, 3639 passed, 0 failed, 4 skipped. Failures: none.
- Added, 3 tests in `EditorFontTests`: the built-in family is monospace on this machine, a missing face gives the built-in one, a proportional face is still used. The existing redraw test now chooses an installed face.
- `HexMouseSelectionTests` and `VimPointerViewTests` pass in full on this Linux machine.
