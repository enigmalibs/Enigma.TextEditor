# FEATURE-99BC-PHASE05 — Links & local images

**Item:** FEATURE-99BC — Markdown preview in a right panel
**Run:** feature/2027-01-01-right-panel-markdown-hex

## Summary

The links of the preview can be clicked, and the images beside the document are shown.

- `MarkdownLink` in Core decides where a link leads: a web page or an e-mail address, a heading, a file, or nowhere. Every other scheme is refused, and so is a path on another machine.
- A web page or an e-mail address goes to the system through `ILinkLauncher`, as one argument and through no command line. A heading comes to the top of the panel. A file opens in a tab. A link that leads nowhere says so on the status line.
- Over a link, the pointer changes and a tip shows where it leads.
- An image is read off the UI thread, from a file found from the document's folder. It is never wider than the text it is in, and it is read again when its file changed and its block is built again.
- Any other image shows its description, as a link to it. The preview makes no network request.

## Files/modules touched

- Created:
  - `src/Enigma.TextEditor.Core/Markdown/MarkdownLink.cs`, `MarkdownLinkKind.cs`
  - `src/Enigma.TextEditor.Desktop/Services/ILinkLauncher.cs`, `LinkLauncher.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/MarkdownBlockRequest.cs`
  - `src/Enigma.TextEditor.Desktop/Views/MarkdownImages.cs`, `MarkdownLinkEventArgs.cs`, `MarkdownTextBlock.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Markdown/MarkdownLinkTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Infrastructure/FakeLinkLauncher.cs`, `Views/MarkdownLinksAndImagesTests.cs`
  - `docs/done/FEATURE-99BC-PHASE05.md`
- Modified:
  - `src/Enigma.TextEditor.Core/Markdown/MarkdownText.cs`
  - `src/Enigma.TextEditor.Desktop/Extensions/ServiceCollectionExtensions.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/MarkdownPreviewViewModel.cs`, `WorkspaceViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/Views/MarkdownBlockView.cs`, `MarkdownPreviewView.axaml`, `MarkdownPreviewView.axaml.cs`, `MarkdownRenderer.cs`
  - `tests/Enigma.TextEditor.Core.UnitTests/Markdown/MarkdownTextTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Infrastructure/EditorHarness.cs`, `MarkdownPreviewHost.cs`, `ViewModels/MarkdownPreviewViewModelTests.cs`
  - `README.md`, `SECURITY.md`, `docs/roadmap.md`, `docs/plan/FEATURE-99BC.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Paths on another machine (`\\server\share`) | Refused, in links and images | On Windows, looking at one sends that machine the user's credentials |
| Images by an absolute path | Not read; the description leads to them | An image is read without being asked for, so only files beside the document are |
| Limits on an image | 32 MB, 16,384 pixels a side, 64 million in all; scaled to 1,600 wide; 20 in a block | A small file can unpack to gigabytes |
| The image's size | Read with SkiaSharp, which Avalonia brings | It tells the size before the picture is decoded; Avalonia's own API does not |
| The launcher | The system's own open, through .NET | Avalonia's needs the window; the editor opens the links of the text this way too |

## Deviations & follow-ups

- A link to a heading of another file (`other.md#part`) opens the file at its usual place.
- SVG images show their description: Avalonia does not draw them.
- `LinkLauncher` itself has no test, since it would open a browser; everything up to it has.
- Fix cycles used: 0 of 3. Two new tests failed while being written: one moved the mouse without its button, and a click on an image did not reach the link it was in, which was fixed.

## Documentation sweep

- `README.md`: links and images in the *Markdown preview* paragraph.
- `SECURITY.md`: the preview, its links and its images are in scope.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-99BC-PHASE01.md` (3783 tests, 4 skipped, 0 warnings).
- **This dev:** 0 warnings, 0 errors; 3898 tests, 3894 passed, 0 failed, 4 skipped.
- Tests added: 40.
