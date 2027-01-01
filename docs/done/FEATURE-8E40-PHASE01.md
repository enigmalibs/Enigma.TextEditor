# FEATURE-8E40-PHASE01 — Shared minimap scrolling

**Item:** FEATURE-8E40 — Minimap for the preview & hex view
**Run:** feature/2027-01-01-minimap-preview-hex

## Summary

What makes the text's minimap scroll it is out of the pane and in `MinimapScroller`, for the hex view and the preview to use next. Nothing changes for the user.

## Files/modules touched

- Created: `src/Enigma.TextEditor.Desktop/Views/MinimapScroller.cs`, `docs/done/FEATURE-8E40-PHASE01.md`
- Modified: `src/Enigma.TextEditor.Desktop/Views/EditorPaneView.axaml.cs`, `docs/roadmap.md`, `docs/plan/FEATURE-8E40.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How far a notch of the wheel goes | Asked of the scrolled content, or 50 pixels when it does not say | That is what Avalonia's scroll viewer does, so the wheel is the same over the map and over the content |
| The caret's mark | Left to the pane, told when the map was updated | What is marked differs from one view to the other |

## Deviations & follow-ups

- No deviation. Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing to change: no behaviour did.

## Build/test evidence

- **Run baseline**, on the run branch @ `8f356c5`, Debug, before the first dev's first change:
  - `dotnet build Enigma.TextEditor.slnx --no-incremental`: 0 warnings, 0 errors;
  - `dotnet test --solution Enigma.TextEditor.slnx --no-build`: 3919 tests, 3915 passed, 0 failed, 4 skipped.
- **This dev:** 0 warnings, 0 errors; 3919 tests, 3915 passed, 0 failed, 4 skipped.
- From here on the suite also runs as six parallel processes of the two test projects, which between them run every test: 3919 here too.
- Tests added: none. `EditorMinimapTests` covers what moved, and passes unchanged.
