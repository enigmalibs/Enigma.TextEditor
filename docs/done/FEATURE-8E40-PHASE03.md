# FEATURE-8E40-PHASE03 — Minimap beside the preview

**Item:** FEATURE-8E40 — Minimap for the preview & hex view
**Run:** feature/2027-01-01-minimap-preview-hex

## Summary

The Markdown preview has the text's minimap in its vertical scrollbar's place.

- A press or a drag brings the text at that place to the middle of the view. The ends of the strip are the ends of the document.
- It counts in characters of the text. The list knows the height of a block only once it has been built, and its estimate changes with each scroll.
- It follows an edit, a resize and the font size. It is not there beside a message.
- The same setting as the others; no mark, since the preview has no caret.

## Files/modules touched

- Created:
  - `src/Enigma.TextEditor.Desktop/Views/MarkdownMinimapScroller.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/MarkdownMinimapTests.cs`
  - `docs/done/FEATURE-8E40-PHASE03.md`
- Modified:
  - `src/Enigma.TextEditor.Core/Settings/AppSettings.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/EditorPreferences.cs`, `FirstRunViewModel.cs`, `MarkdownPreviewViewModel.cs`, `PreferencesViewModel.cs`, `SettingsMenuViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/Views/EditorMinimap.cs`, `FirstRunView.axaml`, `MarkdownPreviewView.axaml`, `MarkdownPreviewView.axaml.cs`, `MinimapScroller.cs`, `SettingsPageView.axaml`
  - `README.md`, `RELEASENOTES.md`, `docs/roadmap.md`, `docs/plan/FEATURE-8E40.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Moves that arrive faster than the view scrolls | Only the last one is gone to | In a 560,000-character document a move took 17 ms (median) and 43 ms (95th percentile) in Debug, and the view would trail behind the pointer |
| An edit that changes no height | The preview's view-model says when it has followed the text, and the map is told again | It is not a scroll, and the window still changes |

## Deviations & follow-ups

- The map goes by the amount of text, so an image, which is a few characters, takes less room in it than on screen.
- The text's map goes by lines drawn, so the two windows are near each other rather than at the same height.
- Fix cycles used: 0 of 3. One new test first looked for the last block by its order among the controls, which scrolling changes; it was corrected before the first whole run.

## Documentation sweep

- `README.md`: the 1.27 callout and the settings paragraph.
- `RELEASENOTES.md`: the *Minimap* section of 1.27.0.
- The hint of the setting, on the settings page and in the welcome dialog.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-8E40-PHASE01.md` (3919 tests, 4 skipped, 0 warnings).
- **This dev:** 0 warnings, 0 errors; 3946 tests, 3942 passed, 0 failed, 4 skipped.
- Tests added: 16, over blocks of very different heights: presses, the ends, a drag, the wheel, edits, a resize, the font size, a message, the keyboard, the setting, 2,000 sections.
- The window was looked at in both themes, from a headless capture.
