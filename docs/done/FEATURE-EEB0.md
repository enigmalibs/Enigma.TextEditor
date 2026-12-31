# FEATURE-EEB0 — Enigma.Avalonia.Desktop 1.4.0

**Item:** FEATURE-EEB0 — Enigma.Avalonia.Desktop 1.4.0
**Branch:** `feature/feature-eeb0-enigma-avalonia-desktop`
**Run:** feature/2026-12-31-packages-review-release

## Summary

`Enigma.Avalonia.Desktop` is at **1.4.0** (was 1.3.0). Its content dialog now focuses its main button as it opens and gives the focus back as it closes, by the same rules `DialogKeyboard` had: the default button, else the first usable one, and content that takes the keyboard keeps it.

`DialogKeyboard` is reduced to what the library does not do: when what had the keyboard before the dialog is gone, the page on screen gets it.

## Files/modules touched

- Modified:
  - `Directory.Packages.props`
  - `src/Enigma.TextEditor.Desktop/Views/DialogKeyboard.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/DialogKeyboardTests.cs`
  - `docs/roadmap.md`
  - `docs/plan/FEATURE-EEB0.md`
- Created:
  - `docs/done/FEATURE-EEB0.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Keep `DialogKeyboard`'s own focus on opening | Removed | With the class detached, all 41 dialog tests passed: two mechanisms were doing the same thing |
| Keep its fallback | Kept, with a test | With the class detached, the new test fails: the keyboard is left nowhere |

## Deviations & follow-ups

- None.
- Fix cycles used: 0 of 3.

## Documentation sweep

- The comment on the pin in `Directory.Packages.props`. Nothing else named the version.

## Build/test evidence

- **Run baseline:** on the run branch @ `82094b7`, Debug, before the first dev branch was cut:
  - `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors;
  - the whole suite: 3631 tests, 3625 passed, 2 failed, 4 skipped. The failures, known on Linux:
    - `HexMouseSelectionTests.APressPastTheLastByteOfAShortRow_SelectsItsLastByte`;
    - `VimPointerViewTests.ADragOverTheLineNumbers_SelectsThoseLines_InLinewiseVisualMode`.
- `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors.
- The whole suite, both test projects run as parallel processes: 3632 tests, 3626 passed, 2 failed, 4 skipped. Failures: the baseline's two.
- Added: `DialogKeyboardTests.WhenWhatHadTheKeyboardIsGone_ItGoesToTheEditor`. It fails without the fallback.
- Enigma.Core and BouncyCastle are no longer among the transitive packages; the solution used neither.
